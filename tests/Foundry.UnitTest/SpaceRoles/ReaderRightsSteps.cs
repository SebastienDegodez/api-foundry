using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Proposal;
using Reqnroll;

// Bindings of reader-rights.feature (A2.2): the roles are decided through the use case of the Administration and kept in the
// real file journal; each person is read from the groups of their identity with the roles in force when they ask, as a
// request does, then decides on a proposal.
namespace Foundry.UnitTest.SpaceRoles;

[Binding]
[Scope(Tag = "reader-rights")]
public sealed class ReaderRightsSteps : IDisposable
{
    private const string AdministratorsGroup = "foundry-admins";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId AcmePayments = new("acme-payments-1.0");
    private static readonly ReviewItemKey Example = new(new OperationKey("GET /payments"), new ItemName("One payment"));

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-reader-rights-").FullName;
    private readonly InMemoryProposalRepository proposals = new();
    private readonly FileRoleJournal journal;
    private ClaimsUserAuthorization? person;
    private MyTeamSpacesViewModel? spaces;
    private Exception? refusal;

    public ReaderRightsSteps()
    {
        journal = new FileRoleJournal(directory);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^une proposition d'acme-payments à relire dans payments-team$")]
    public Task AProposal() => new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(AcmePayments, Payments, "acme-payments", "1.0",
        "acme-payments-1.0", [new SubmittedFile("examples/acme-payments-1.0.examples.yaml", "kind: APIExamples\n")],
        [new ReviewItemDraft(new OperationKey("GET /payments"), "One payment", "nominal")], [], [], [], null), Token);

    [Given(@"^(?:que )?(\S+) est (Lecteur|Contributeur|Administrateur d'espace) de payments-team$")]
    public Task Given(string group, string role) => DecideAsync(group, role switch
    {
        "Lecteur" => SpaceRole.Reader,
        "Contributeur" => SpaceRole.Contributor,
        _ => SpaceRole.Administrator,
    });

    [Given(@"^(?:que )?le rôle de (\S+) dans payments-team est retiré$")]
    public Task Withdrawn(string group) => DecideAsync(group, null);

    [When(@"^\S+, (?:du groupe|des groupes) (.+?), (?:tente d'accepter|accepte) l'exemple proposé$")]
    public Task Accept(string groups) => AcceptAsync(GroupsOf(groups));

    [When(@"^\S+, connecté·e avec l'adresse (vérifiée|non vérifiée|à la vérification inconnue) (\S+), (?:tente d'accepter|accepte) l'exemple proposé$")]
    public Task AcceptAs(string verified, string address) => AcceptAsync([
        new Claim(ClaimsUserAuthorization.EmailClaim, address),
        .. verified == "à la vérification inconnue" ? Array.Empty<Claim>() : [new Claim(ClaimsUserAuthorization.EmailVerifiedClaim, verified == "vérifiée" ? "true" : "false")]]);

    [Then(@"^\S+, (?:du groupe|des groupes) (.+?), gère les API de (\S+)$")]
    public async Task ThePersonManagesTheApisOf(string groups, string space)
    {
        await SignInAsync(GroupsOf(groups));
        Assert.Equal([new TeamSpaceId(space)], person!.ManageableTeamSpaces(new ApiName("acme-payments")));
    }

    [Then(@"^\S+, (?:du groupe|des groupes) (.+?), ne gère les API d'aucun espace$")]
    public async Task ThePersonManagesTheApisOfNoSpace(string groups)
    {
        await SignInAsync(GroupsOf(groups));
        Assert.Empty(person!.ManageableTeamSpaces(new ApiName("acme-payments")));
    }

    [When(@"^\S+, (?:du groupe|des groupes) (.+?), ouvre ses espaces$")]
    public async Task OpenSpaces(string groups)
    {
        await SignInAsync(GroupsOf(groups));
        spaces = await new ListMyTeamSpacesUseCase(new FileSpaceJournal(directory), person!).HandleAsync(Token);
    }

    private static Claim[] GroupsOf(string groups) => [.. groups.Split(" et ").Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group))];

    private async Task SignInAsync(Claim[] claims)
    {
        var roles = await journal.ReadAllAsync(Token);
        var identity = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        person = new ClaimsUserAuthorization(() => identity, AdministratorsGroup, () => PartnerCompanies.None, () => InstanceRights.Of(roles, []));
    }

    private async Task AcceptAsync(Claim[] claims)
    {
        await SignInAsync(claims);
        var accept = new AcceptItemUseCase(new ProposalAccess(proposals, person!, new Unowned()), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock());
        refusal = await Record.ExceptionAsync(() => accept.HandleAsync(new AcceptItemCommand(AcmePayments, Payments, Example, new Reviewer("reviewer")), Token));
    }

    [Then(@"^ses espaces sont « (.+) »$")]
    public void SpacesAre(string expected) =>
        Assert.Equal(expected, string.Join(", ", spaces!.Spaces.Select(space => $"{space.Name} : {(space.Changeable ? space.Administered ? "administrer" : "lire et modifier" : "lire")}")));

    [Then(@"^aucun espace ne lui est proposé$")]
    public void NoSpace() => Assert.Empty(spaces!.Spaces);

    [Then(@"^l'exemple est accepté$")]
    public async Task Accepted()
    {
        Assert.Null(refusal);
        Assert.True(await DecidedAsync());
    }

    [Then(@"^l'exemple reste à relire$")]
    public async Task StillToReview() => Assert.False(await DecidedAsync());

    [Then(@"^la demande est refusée car \S+ est Lecteur de (\S+)$")]
    public void RefusedToAReader(string space) => Assert.Equal(space, Assert.IsType<ReaderMayNotChangeException>(refusal).TeamSpace);

    [Then(@"^la demande est refusée car \S+ n'est pas membre de (\S+)$")]
    public void RefusedToAStranger(string space) => Assert.Equal(space, Assert.IsType<NotATeamSpaceMemberException>(refusal).TeamSpace);

    [Then(@"^(\S+) est un espace de \S+$")]
    public void ASpaceOfTheirs(string space) => Assert.Contains(new TeamSpaceId(space), person!.TeamSpaces());

    [Then(@"^(\S+) n'est pas un espace de \S+$")]
    public void NotASpaceOfTheirs(string space) => Assert.DoesNotContain(new TeamSpaceId(space), person!.TeamSpaces());

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task DecideAsync(string group, SpaceRole? role) => new DecideSpaceRoleUseCase(journal, TimeProvider.System, SignedInUser.Administrator())
        .HandleAsync(new DecideSpaceRoleCommand(new RoleDecisionId(Guid.NewGuid()), Payments, new RoleChoice((RoleHolder?)PersonEmail.Named(group) ?? GroupName.Named(group)!, role), "Thomas"), Token);

    private async Task<bool> DecidedAsync() =>
        (await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(AcmePayments, Payments), Token)).Items.Single().Decision == Decision.Accepted;
}
