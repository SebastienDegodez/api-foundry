using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

// Bindings of api-rights.feature (A2.2): Thomas, who administers the instance, decides through the use cases of the
// Administration; the roles, the rights on single APIs and the visibilities are kept in the real file journals. Each person is
// read from the claims of their identity with the rights in force when they ask, as a request does, then chooses who may
// read an API, which asks « API: Manage ».
namespace Foundry.UnitTest.ApiRights;

[Binding]
[Scope(Tag = "api-rights")]
public sealed class ApiRightsSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string None = "aucun";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Checkout = new("checkout-team");

    private static readonly ReviewItemKey Example = new(new OperationKey("GET /payments"), new ItemName("One payment"));

    private static readonly Dictionary<SpaceRole, string> Roles = new()
    {
        [SpaceRole.Reader] = "Lecteur",
        [SpaceRole.Contributor] = "Contributeur",
        [SpaceRole.Administrator] = "Administrateur d'espace",
    };

    private static readonly Dictionary<ApiRight, string> Rights = new()
    {
        [ApiRight.Read] = "Lire",
        [ApiRight.Modify] = "Modifier",
        [ApiRight.Manage] = "Gérer",
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-api-rights-").FullName;
    private readonly InMemoryProposalRepository proposals = new();
    private readonly PassTime clock = new();
    private readonly Dictionary<string, TeamSpaceId> owners = new(StringComparer.Ordinal);
    private readonly List<Exception?> refusals = [];
    private readonly FileRoleJournal roles;
    private readonly FileApiRightJournal given;
    private ApiRightsViewModel? shown;
    private ExplainedApiRightsViewModel? explained;
    private MyTeamSpacesViewModel? spaces;
    private SpaceRolesViewModel? members;

    public ApiRightsSteps()
    {
        roles = new FileRoleJournal(directory);
        given = new FileApiRightJournal(directory);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^(\S+) et (\S+), API de payments-team, et (\S+), API de checkout-team$")]
    public void TheApis(string first, string second, string other) => (owners[first], owners[second], owners[other]) = (Payments, Payments, Checkout);

    [Given(@"^(?:qu')?(\S+) est passée à checkout-team$")]
    public void TheApiLeftTheSpace(string api) => owners[api] = Checkout;

    [Given(@"^(?:qu')?(\S+) est privée$")]
    public Task PrivateApi(string api) => new ChooseApiVisibilityUseCase(Catalogue(), Visibilities(), clock, SignedInUser.ManagerOf(owners[api].Value)).HandleAsync(
        new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(api), ApiVisibility.Private, "Inès"), Token);

    [Given(@"^(?:que )?(\S+) est (Lecteur|Contributeur|Administrateur d'espace) de (payments-team|checkout-team)$")]
    public Task Role(string holder, string role, string space) => new DecideSpaceRoleUseCase(roles, clock, Thomas()).HandleAsync(
        new DecideSpaceRoleCommand(new RoleDecisionId(Guid.NewGuid()), new TeamSpaceId(space), new RoleChoice(HolderNamed(holder), Roles.Single(one => one.Value == role).Key), "Thomas"), Token);

    [Given(@"^(?:que )?Thomas a donné « API : (Lire|Modifier|Gérer) » sur (\S+) à (\S+) le (\S+)$")]
    public Task Give(string right, string api, string holder, string day) =>
        DecideAsync(Thomas(), api, holder, Rights.Single(one => one.Value == right).Key, day);

    [Given(@"^une proposition d'exemples d'(\S+) et une d'(\S+) à relire$")]
    public async Task ProposalsToReview(string first, string second)
    {
        foreach (var api in (string[])[first, second])
        {
            await new SubmitProposalUseCase(proposals).HandleAsync(new SubmitProposalCommand(new ProposalId(api), Payments, api, "1.0", api,
                [new SubmittedFile($"examples/{api}.examples.yaml", "kind: APIExamples\n")], [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")], [], [], [], null), Token);
        }
    }

    [When(@"^(\S+) (?:accepte|tente d'accepter) l'exemple proposé pour (\S+)$")]
    public async Task Accept(string holder, string api)
    {
        var accept = new AcceptItemUseCase(new ProposalAccess(proposals, await SignInAsync(holder)), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock());
        await TryAsync(() => accept.HandleAsync(new AcceptItemCommand(new ProposalId(api), Payments, Example, new Reviewer(holder)), Token));
    }

    [Then(@"^l'exemple d'(\S+) est accepté$")]
    public async Task Accepted(string api)
    {
        Assert.Null(refusals.Last());
        Assert.Equal(0, await PendingOf(api));
    }

    [Then(@"^l'exemple d'(\S+) reste à relire$")]
    public async Task StillToReview(string api) => Assert.Equal(1, await PendingOf(api));

    [Then(@"^la demande est refusée car il ne fait que lire \S+$")]
    public void ReaderOfTheApi() => Assert.Equal("payments-team", Assert.IsType<ReaderMayNotChangeException>(refusals.Last()).TeamSpace);

    [Then(@"^(\S+) (ne peut rien changer|peut changer au moins une API) dans (\S+)$")]
    public async Task ChangesSomething(string holder, string outcome, string space)
    {
        var person = await SignInAsync(holder);
        var refused = Record.Exception(() => person.RequireChangeOfAnApi(new TeamSpaceId(space)));
        Assert.Equal(outcome == "ne peut rien changer" ? typeof(ReaderMayNotChangeException) : null, refused?.GetType());
    }

    [StepDefinition(@"^(?:que )?Thomas (?:a retiré|retire) l'exception de (\S+) sur (\S+) le (\S+)$")]
    public async Task Withdraw(string holder, string api, string day)
    {
        await DecideAsync(Thomas(), api, holder, null, day);
        await OpenAsync();
    }

    [When(@"^Thomas tente de donner « API : Gérer » sur (\S+) à (\S+)$")]
    public Task TryToGive(string api, string holder) => TryAsync(() => DecideAsync(Thomas(), api, holder, ApiRight.Manage, "2026-12-23"));

    [When(@"^Thomas ouvre les exceptions de payments-team$")]
    public Task Open() => OpenAsync();

    [When(@"^Thomas, aussi membre de payments-team, ouvre les exceptions$")]
    public async Task OpenAsAMember() => shown = await ListAsync(SignedInUser.AdministratorAndMemberOf("payments-team"));

    [When(@"^Thomas demande pourquoi chacun a son droit sur (\S+)$")]
    public async Task Explain(string api) => explained = await ExplainAsync(Thomas(), api);

    [When(@"^(\S+) nomme (\S+) (Lecteur|Contributeur|Administrateur d'espace) de (\S+)$")]
    public Task Name(string caller, string holder, string role, string space) => DecideRoleAsync(caller, holder, Roles.Single(one => one.Value == role).Key, space);

    [When(@"^(?!Thomas)(\S+) donne « API : (Modifier|Gérer) » sur (\S+) à (\S+)$")]
    public async Task GiveAs(string caller, string right, string api, string holder)
    {
        var person = await SignInAsync(caller);
        await TryAsync(() => DecideAsync(person, api, holder, Rights.Single(one => one.Value == right).Key, "2026-12-24", caller));
    }

    [When(@"^(\S+) retire à (\S+) son rôle dans (\S+)$")]
    public Task WithdrawRole(string caller, string holder, string space) => DecideRoleAsync(caller, holder, null, space);

    [When(@"^(\S+) retire à (\S+) son exception sur (\S+)$")]
    public async Task WithdrawAs(string caller, string holder, string api)
    {
        var person = await SignInAsync(caller);
        await TryAsync(() => DecideAsync(person, api, holder, null, "2026-12-24", caller));
    }

    [When(@"^(\S+) ouvre les droits de (\S+)$")]
    public async Task OpenRights(string caller, string space)
    {
        var person = await SignInAsync(caller);
        var query = new TeamSpaceId(space);
        await TryAsync(async () => shown = await new ListApiRightsUseCase(given, Apis(), person).HandleAsync(new ListApiRightsQuery(query), Token));
        await TryAsync(async () => members = await new ListSpaceRolesUseCase(roles, person).HandleAsync(new ListSpaceRolesQuery(query), Token));
        await TryAsync(async () => explained = await new ExplainApiRightsUseCase(roles, given, Apis(), person).HandleAsync(new ExplainApiRightsQuery(query, new ApiName("acme-payments")), Token));
    }

    [Then(@"^l'écran affiche (\S+) Contributeur, avec « Gérer » sur (\S+), par (\S+)$")]
    public void ShownAsGiven(string holder, string api, string by)
    {
        Assert.All(refusals, Assert.Null);
        Assert.Contains(new HeldRoleViewModel(RoleHolderKind.Person, holder, SpaceRole.Contributor), members!.Roles);
        Assert.Equal((holder, api, ApiRight.Manage, by), shown!.Given.Select(one => (one.Name, one.Api, one.Right, one.Person)).Single());
        Assert.Equal((by, by), (members.Decisions[0].Person, shown.Decisions[0].Person));
    }

    [Then(@"^l'écran affiche les membres et les droits sur acme-payments$")]
    public void MembersShown()
    {
        Assert.All(refusals, Assert.Null);
        string[] holders = ["payments-team", "ines@acme.example", "lucas@acme.example"];
        Assert.Equal(holders, members!.Roles.Select(one => one.Name));
        Assert.Equal(holders, explained!.Rights.Select(one => one.Name));
        Assert.Equal(["acme-payments", "acme-refunds"], shown!.Apis);
    }

    [Then(@"^rien ne s'affiche car (\S+) n'est pas membre de (\S+)$")]
    public void NothingShownTo(string holder, string space)
    {
        Assert.Contains('@', holder);
        Assert.Equal([space, space, space], refusals.Select(refusal => Assert.IsType<NotATeamSpaceMemberException>(refusal).TeamSpace));
    }

    [Then(@"^(\S+) n'a plus aucun droit affiché$")]
    public void NothingShownOf(string holder)
    {
        Assert.All(refusals, Assert.Null);
        Assert.DoesNotContain(holder, members!.Roles.Select(one => one.Name));
        Assert.Empty(shown!.Given);
    }

    [Then(@"^les droits de (\S+) (se changent|ne se changent pas)$")]
    public void Manageable(string space, string outcome) => Assert.Equal((space, outcome == "se changent"), (members!.Space, members.Manageable));

    [Then(@"^la demande est refusée car « Membres : Gérer » lui manque dans (\S+)$")]
    public void MembersManagementMissing(string space) => Assert.Equal(space, Assert.IsType<MembersManagementMissingException>(refusals.Last()).TeamSpace);

    [Then(@"^la demande est refusée car (\S+) n'est pas membre de (\S+)$")]
    public void NotAMember(string holder, string space)
    {
        Assert.Contains('@', holder);
        Assert.Equal(space, Assert.IsType<NotATeamSpaceMemberException>(refusals.Last()).TeamSpace);
    }

    [When(@"^(\S+) (?:tente de rendre|rend) (\S+) privée$")]
    public async Task MakePrivate(string holder, string api)
    {
        var person = await SignInAsync(holder);
        await TryAsync(() => new ChooseApiVisibilityUseCase(Catalogue(), Visibilities(), clock, person).HandleAsync(
            new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(api), ApiVisibility.Private, holder), Token));
    }

    [Then(@"^(\S+) est privée par décision de (\S+)$")]
    public async Task PrivateBy(string api, string holder)
    {
        Assert.Null(refusals.Last());
        var visibility = await VisibilityOf(api, holder);
        Assert.Equal((ApiVisibility.Private, holder), (visibility.Visibility, visibility.Decisions[0].Person));
    }

    [Then(@"^(\S+) voit toujours (\S+)$")]
    public async Task StillSees(string holder, string api) => Assert.Equal("payments-team", (await VisibilityOf(api, holder)).MissingRightIn);

    [When(@"^(\S+) ouvre ses espaces$")]
    public async Task OpenSpaces(string holder) => spaces = new ListMyTeamSpacesUseCase(await SignInAsync(holder)).Handle();

    [Then(@"^ses espaces sont$")]
    public void SpacesAre(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["espace"], row["droit"] == "Modifier", row["API à modifier"])),
        spaces!.Spaces.Select(space => (space.Name, space.Changeable, string.Join(", ", space.ChangeableApis))));

    [Then(@"^(\S+) ne peut toujours pas changer l'espace payments-team$")]
    public async Task StillAReader(string holder)
    {
        var person = await SignInAsync(holder);
        Assert.Throws<ReaderMayNotChangeException>(() => person.RequireChange(Payments));
    }

    [Then(@"^la demande est refusée car « API : Gérer » lui manque dans (\S+)$")]
    public void ManagementMissing(string space) => Assert.Equal(space, Assert.IsType<ApiManagementMissingException>(refusals.Last()).TeamSpace);

    [Then(@"^la demande est refusée car réservée à l'équipe propriétaire$")]
    public void OwnerTeamOnly() => Assert.IsType<VisibilityReservedToOwnerTeamException>(refusals.Last());

    [Then(@"^la demande est refusée car (\S+) n'est pas une API de payments-team$")]
    public async Task NotOwned(string api)
    {
        var refused = Assert.IsType<ApiNotOwnedBySpaceException>(refusals.Last());
        Assert.Equal((new ApiName(api), Payments), (refused.Api, refused.Space));
        await TryAsync(() => ExplainAsync(Thomas(), api));
        Assert.IsType<ApiNotOwnedBySpaceException>(refusals.Last());
        Assert.Empty((await ListAsync(Thomas())).Decisions);
    }

    [Then(@"^les droits affichés sont$")]
    public void RightsAre(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => string.Join(" | ", row.Values)),
        explained!.Rights.Select(right => string.Join(" | ", right.Name, right.Role is { } role ? Roles[role] : None, Rights[right.Right],
            right.Given is { } by ? $"exception de {by.Person} le {DayOf(by.At)}" : "son rôle dans l'espace")));

    [Then(@"^les API proposées sont « (.+) »$")]
    public void ApisAre(string expected) => Assert.Equal(expected, string.Join(", ", shown!.Apis));

    [Then(@"^aucune exception n'est affichée$")]
    public void NothingGiven() => Assert.Empty(shown!.Given);

    [Then(@"^les exceptions affichées sont « (.+) »$")]
    public void GivenAre(string expected) => Assert.Equal(expected,
        string.Join(", ", shown!.Given.Select(one => $"{one.Name} · {one.Api} : {Rights[one.Right]} · {one.Person} · {DayOf(one.At)}")));

    [Then(@"^le journal des exceptions affiche$")]
    public void JournalIs(DataTable expected) => Assert.Equal(
        expected.Header.Concat(expected.Rows.Select(row => row[0])),
        shown!.Decisions.Select(one => $"{one.Person} · {DayOf(one.At)} · {one.Name} · {one.Api} : {TextOf(one.From)} → {TextOf(one.To)}"));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SignedInUser Thomas() => SignedInUser.Administrator();

    private static RoleHolder HolderNamed(string text) => (RoleHolder?)PersonEmail.Named(text) ?? GroupName.Named(text)!;

    private static string TextOf(ApiRight? right) => right is { } held ? Rights[held] : None;

    private static string DayOf(DateTimeOffset at) => at.ToString(Day, CultureInfo.InvariantCulture);

    private async Task TryAsync(Func<Task> request) => refusals.Add(await Record.ExceptionAsync(request));

    private Task DecideAsync(IUserAuthorization caller, string api, string holder, ApiRight? right, string day, string person = "Thomas")
    {
        clock.Now = new DateTimeOffset(DateOnly.ParseExact(day, Day, CultureInfo.InvariantCulture), new TimeOnly(9, 0), TimeSpan.Zero);
        return new DecideApiRightUseCase(given, Apis(), clock, caller).HandleAsync(
            new DecideApiRightCommand(new RoleDecisionId(Guid.NewGuid()), Payments, new ApiRightChoice(new HeldApi(HolderNamed(holder), new ApiName(api)), right), person), Token);
    }

    private async Task<int> PendingOf(string api) => (await proposals.FindAsync(new ProposalId(api), Payments, Token))!.PendingCount();

    private async Task DecideRoleAsync(string caller, string holder, SpaceRole? role, string space)
    {
        var person = await SignInAsync(caller);
        await TryAsync(() => new DecideSpaceRoleUseCase(roles, clock, person).HandleAsync(
            new DecideSpaceRoleCommand(new RoleDecisionId(Guid.NewGuid()), new TeamSpaceId(space), new RoleChoice(HolderNamed(holder), role), caller), Token));
    }

    private async Task OpenAsync() => shown = await ListAsync(Thomas());

    private Task<ApiRightsViewModel> ListAsync(IUserAuthorization caller) =>
        new ListApiRightsUseCase(given, Apis(), caller).HandleAsync(new ListApiRightsQuery(Payments), Token);

    private Task<ExplainedApiRightsViewModel> ExplainAsync(IUserAuthorization caller, string api) =>
        new ExplainApiRightsUseCase(roles, given, Apis(), caller).HandleAsync(new ExplainApiRightsQuery(Payments, new ApiName(api)), Token);

    /// <summary>The person of this address, or a member of this group alone, with the rights in force now.</summary>
    private async Task<IUserAuthorization> SignInAsync(string holder)
    {
        var rights = InstanceRights.Of(await roles.ReadAllAsync(Token), await given.ReadAllAsync(Token));
        Claim[] claims = holder.Contains('@', StringComparison.Ordinal)
            ? [new(ClaimsUserAuthorization.EmailClaim, holder), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true")]
            : [new(ClaimsUserAuthorization.GroupsClaim, holder)];
        var identity = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        return new ClaimsUserAuthorization(() => identity, "foundry-admins", () => PartnerCompanies.None, () => rights);
    }

    private async Task<ApiVisibilityViewModel> VisibilityOf(string api, string holder) =>
        await new ReadApiVisibilityUseCase(Catalogue(), Visibilities(), await SignInAsync(holder)).HandleAsync(new ReadApiVisibilityQuery(new ApiName(api)), Token);

    private CatalogueSpaceApis Apis() => new(new TeamSpaceApis(Catalogue()));

    private VisibleKeptCatalogue Catalogue() => new(new KeptApis(owners), Visibilities());

    private FileVisibilityJournal Visibilities() => new(directory);

    /// <summary>The catalogue the last pass kept: each API with the team that owns it.</summary>
    private sealed class KeptApis(IReadOnlyDictionary<string, TeamSpaceId> owners) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(InternalCatalogue.Of(
            owners.Select(owned => new CatalogueEntry(new ServedApi(ApiIdentity.Of(owned.Key, "1.0"), ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([owned.Value]), new ImportDate(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero))))),
            new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero)));
    }
}
