using System.Security.Claims;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

// Bindings of agent-review.feature (PRD-access, A6.8): the use cases that decide on a proposal, asked by Karim or by an agent of his, each
// read from the claims of the identity as a request does. A decision refused reads nothing else: the ports it would use are absent.
namespace Foundry.UnitTest.AgentRights;

[Binding]
[Scope(Tag = "agent-review")]
public sealed class AgentReviewSteps
{
    private const string Page = "portail";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ApiName Cart = new("cart-api");
    private static readonly MigrationGuideId Guide = new("0000000000000000");
    private static readonly ProposalId Examples = new("cart-api-1.0");
    private static readonly ProposedContractId Proposed = new("cart-api-from-traffic");
    private static readonly ReviewItemKey Example = new(new OperationKey("GET /carts/{id}"), new ItemName("nominal-1"));
    private static readonly Reviewer Karim = new("Karim");

    private static readonly Dictionary<string, Func<IProposalAccess, Task>> Decisions = new()
    {
        ["refuse un exemple"] = access => new RejectItemUseCase(access, null!, null!, new FixedDecisionClock())
            .HandleAsync(new RejectItemCommand(Examples, Payments, Example, Karim, new DecisionReason("hors sujet")), Token),
        ["corrige un exemple"] = access => new CorrectItemUseCase(access, null!, null!, null!, null!)
            .HandleAsync(new CorrectItemCommand(Examples, Payments, Example, Karim, new Correction("request.parameters.id", "43")), Token),
        ["annule une acceptation"] = access => new CancelAutomaticAcceptanceUseCase(access, null!, null!, null!, null!)
            .HandleAsync(new CancelAutomaticAcceptanceCommand(Examples, Payments, Example, Karim, new ProposalId("withdrawal")), Token),
        ["approuve la proposition"] = access => new ApproveProposalUseCase(access, null!, null!)
            .HandleAsync(new ApproveProposalCommand(Examples, Payments), Token),
        ["réécrit le texte de la PR"] = access => new EditPullRequestDescriptionUseCase(access, null!)
            .HandleAsync(new EditPullRequestDescriptionCommand(Examples, Payments, "Exemples", "De cart-api"), Token),
        ["ouvre la PR"] = access => new OpenPullRequestUseCase(access, null!, null!, null!, null!)
            .HandleAsync(new OpenPullRequestCommand(Examples, Payments, RepositoryBranch.Of(Forge.GitHub, "acme/payments", "main"), Karim), Token),
        ["accepte un contrat proposé"] = access => new AcceptProposedContractUseCase(null!, null!, null!, access.User())
            .HandleAsync(new AcceptProposedContractCommand(Payments, Proposed, Karim), Token),
        ["rejette un contrat proposé"] = access => new RejectProposedContractUseCase(null!, null!, null!, access.User())
            .HandleAsync(new RejectProposedContractCommand(Payments, Proposed, Karim, new DecisionReason("incomplet")), Token),
        ["accepte un guide de migration"] = access => new AcceptMigrationGuideUseCase(null!, null!, null!, TimeProvider.System, access.User())
            .HandleAsync(new AcceptMigrationGuideCommand(Cart, Guide, null!), Token),
        ["rejette un guide de migration"] = access => new RejectMigrationGuideUseCase(null!, null!, null!, TimeProvider.System, access.User())
            .HandleAsync(new RejectMigrationGuideCommand(Cart, Guide), Token),
        ["initialise un dépôt SDK"] = access => new InitialiseSdkRepositoryUseCase(access.User(), null!, null!, null!, null!)
            .HandleAsync(new InitialiseSdkRepositoryCommand(null!, new SdkTarget(Cart, ClientLanguage.CSharp)), Token),
    };

    private readonly InMemoryProposalRepository proposals = new();
    private Exception? refusal;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Given(@"^Karim, contributeur de payments-team$")]
    public static void Contributor() => RightsOf(Person()).RequireChange(Payments);

    [Given(@"^une proposition pour cart-api$")]
    public Task Submitted() => SubmitAsync(Person());

    [When(@"^son agent propose des exemples pour cart-api$")]
    public Task AgentSubmits() => SubmitAsync(Agent());

    [Given(@"^Karim accepte ses exemples (depuis la page web)$")]
    [When(@"^Karim accepte un exemple (.+)$")]
    public Task KarimAccepts(string means) => AcceptAsync(means switch
    {
        "depuis la page web" => Person(),
        "depuis une page déclarée" => PresentedBy(Page),
        _ => PersonalToken(),
    });

    [When(@"^son agent accepte un exemple$")]
    public Task AgentAccepts() => AcceptAsync(Agent());

    [When(@"^un programme accepte un exemple avec le jeton de Karim$")]
    public Task ProgramAccepts() => AcceptAsync(PresentedBy("foundry-mcp"));

    [When(@"^son agent ((?:refuse|corrige|annule|approuve|réécrit|ouvre|rejette|initialise) .+|accepte un (?:contrat|guide) .+)$")]
    public async Task AgentDecides(string decision) => refusal = await Record.ExceptionAsync(() => Decisions[decision](AccessOf(Agent())));

    [Then(@"^c'est refusé, car une personne doit relire$")]
    public void Refused() => Assert.Equal("ReviewNeedsAPerson", Assert.IsType<ReviewNeedsAPersonException>(refusal).Message);

    [Then(@"^la proposition attend une relecture$")]
    public async Task Waits() => Assert.Equal(Decision.Pending, await DecisionAsync());

    [Then(@"^l'exemple est accepté$")]
    public async Task Accepted()
    {
        Assert.Null(refusal);
        Assert.Equal(Decision.Accepted, await DecisionAsync());
    }

    private async Task<Decision> DecisionAsync() =>
        Assert.Single((await new RetrieveProposalUseCase(proposals, RightsOf(Person())).HandleAsync(new RetrieveProposalQuery(Examples, Payments), Token)).Items).Decision;

    private Task SubmitAsync(ClaimsPrincipal user) =>
        new SubmitProposalUseCase(proposals, RightsOf(user)).HandleAsync(new SubmitProposalCommand(Examples, Payments, "cart-api", "1.0", Examples.Value,
            [new SubmittedFile("examples/cart-api-1.0.examples.yaml", "kind: APIExamples\n")], [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]), Token);

    private async Task AcceptAsync(ClaimsPrincipal user) => refusal = await Record.ExceptionAsync(() =>
        new AcceptItemUseCase(AccessOf(user), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock())
            .HandleAsync(new AcceptItemCommand(Examples, Payments, Example, Karim), Token));

    private ProposalAccess AccessOf(ClaimsPrincipal user) => new(proposals, RightsOf(user), new Unowned());

    private static ClaimsPrincipal Person(params Claim[] others) =>
        new(new ClaimsIdentity([new("sub", "karim"), new(ClaimsUserAuthorization.GroupsClaim, Payments.Value), .. others], "test", "sub", ClaimsUserAuthorization.GroupsClaim));

    private static ClaimsPrincipal Agent() => Person(new Claim(ClaimsUserAuthorization.ConsentClaim, Payments.Value));

    /// <summary>Karim's token, as the entry point reads it from this client.</summary>
    private static ClaimsPrincipal PresentedBy(string client)
    {
        var user = Person(new Claim("azp", client));
        UserAuthorizationModule.MarkProgram(user, [Page]);
        return user;
    }

    private static ClaimsPrincipal PersonalToken() => PersonalTokenIdentity.Of(
        new TokenBearer(new IdentifiedPerson(new PersonId("https://sso.acme.example", "42"), new PersonStanding("Karim", [GroupName.Named(Payments.Value)!])),
            new TokenScope(Payments, TokenAbility.Proposal)), "sub");

    private static ClaimsUserAuthorization RightsOf(ClaimsPrincipal user) =>
        new(() => user, "foundry-admins", () => PartnerCompanies.None, () => InstanceRights.Of(InstanceRoles.Of([]), []));
}
