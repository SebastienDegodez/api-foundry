using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Reqnroll;

// Bindings of agent-administration.feature (PRD-access, A6.8): what a person gives their agent is kept in the real file; the person and the agent are
// each read from the claims of their identity, with the roles in force when they ask, as a request does.
namespace Foundry.UnitTest.AgentRights;

[Binding]
[Scope(Tag = "agent-administration")]
public sealed class AgentAdministrationSteps : IDisposable
{
    private const string Issuer = "https://sso.acme.example";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly DateTimeOffset Morning = new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);
    private static readonly RoleTrace Decided = new("Nadia", Morning);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-agent-administration-").FullName;
    private readonly PassTime clock = new() { Now = Morning };
    private readonly AgentJournal journal;
    private readonly OwnedApis apis = new();
    private readonly List<Claim> claimed = [];
    private readonly Dictionary<(string Person, TeamSpaceId Space), SpaceRole> roles = new()
    {
        [("Inès", Payments)] = SpaceRole.Administrator,
        [("Inès", Checkout)] = SpaceRole.Administrator,
        [("Karim", Payments)] = SpaceRole.Contributor,
        [("Nadia", Payments)] = SpaceRole.Contributor,
    };

    // The agent of the scenario: the last one connected or that waits.
    private (string Person, string Client) agent;
    private string[] before = [];
    private Exception? refusal;

    public AgentAdministrationSteps() => journal = new AgentJournal(new FileAgentLines(directory), Assert.Fail);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private string[] Kept => File.ReadAllLines(Path.Combine(directory, ".access", "agents.jsonl"));

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^l'agent « (.+) » (?:de |d')(\S+), connecté pour lire payments-team$")]
    public async Task Connected(string client, string person)
    {
        await Waits(client, person);
        await ConnectAsync(null);
    }

    [Given(@"^l'agent « (.+) » (?:de |d')(\S+), qui attend$")]
    public Task Waits(string client, string person)
    {
        agent = (person, client);
        return new PresentAgentUseCase(journal, clock, RightsOf(Person(person))).HandleAsync(new PresentAgentCommand(NewId(), Named()), Stop);
    }

    [When(@"^(\S+) le connecte pour lire payments-team et gérer « (.+) » (\d+) jours$")]
    public Task ConnectsWith(string person, string api, int days)
    {
        Assert.Equal(agent.Person, person);
        return TryAsync(() => ConnectAsync(new AdministrationGiven(AgentCharge.On(new ApiName(api)), days)));
    }

    [Given(@"^(Inès|Karim|Nadia) lui donne à gérer (« .+ »|les rôles) pour (-?\d+) jours$")]
    [When(@"^(Inès|Karim|Nadia) lui donne à gérer (« .+ »|les rôles) pour (-?\d+) jours$")]
    public Task Gives(string person, string what, int days) => GiveAsync(Person(person), ChargeOf(what), days);

    [Given(@"^(Inès) lui retire l'administration$")]
    [When(@"^(Inès) lui retire l'administration$")]
    public Task Withdraws(string person)
    {
        before = Kept;
        return WithdrawAsync(Person(person));
    }

    [When(@"^Karim change l'administration de cet agent$")]
    public Task SomebodyElseGives() => GiveAsync(Person("Karim"), AgentCharge.On(new ApiName("refunds-api")), 7);

    [When(@"^Karim retire l'administration de cet agent$")]
    public Task SomebodyElseWithdraws() => WithdrawAsync(Person("Karim"));

    [When(@"^l'agent se donne à gérer les rôles$")]
    public async Task GivesItself() => await GiveAsync(await AgentAsync(), AgentCharge.Roles, 7);

    [When(@"^l'agent se retire l'administration$")]
    public async Task WithdrawsItself() => await WithdrawAsync(await AgentAsync());

    [When(@"^Inès (donne|retire) à l'agent le droit de proposer$")]
    public Task Changes(string change) => TryAsync(() => new ChangeAgentRightsUseCase(journal, SignedIn(Person("Inès")), clock, RightsOf(Person("Inès")))
        .HandleAsync(new ChangeAgentRightsCommand(NewId(), Reference(), change is "donne"), Stop));

    [Given(@"^Inès déconnecte l'agent$")]
    public Task Disconnects() => new DisconnectAgentUseCase(journal, SignedIn(Person("Inès")), clock, RightsOf(Person("Inès")))
        .HandleAsync(new DisconnectAgentCommand(NewId(), Reference()), Stop);

    [Given(@"^Inès quitte payments-team$")]
    public void Leaves() => roles.Remove(("Inès", Payments));

    [When(@"^Inès n'administre plus payments-team$")]
    public void AdministersNoMore() => roles[("Inès", Payments)] = SpaceRole.Contributor;

    [Given(@"^le jeton d'Inès prétend « (.+) » à « (.+) »$")]
    public void Claims(string claim, string value) => claimed.Add(new Claim(claim, value));

    [When(@"^on est le « (.+) »$")]
    public void ItIs(string instant) => clock.Now = DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    [Then(@"^l'agent n'administre rien$")]
    public async Task AdministersNothing()
    {
        var rights = RightsOf(await AgentAsync());
        Assert.Throws<AgentMayNotAdministerException>(() => rights.RequireTokenPermission(TokenAbility.Administration));
        await ReachesNothing();
    }

    // The route opens, as the agent was given something; what it was given is nothing any more.
    [Then(@"^l'agent n'administre rien, même si la page l'écrit encore$")]
    public async Task ReachesNothing()
    {
        await AdministersNoSpaceNorInstance();
        await ManagesNot("cart-api");
        await ManagesNot("refunds-api");
    }

    [Then(@"^l'agent gère « (.+) » pour payments-team$")]
    public async Task Manages(string api)
    {
        var rights = RightsOf(await AgentAsync());
        rights.RequireTokenPermission(TokenAbility.Administration);
        Assert.Equal([Payments], rights.ManageableTeamSpaces(new ApiName(api)));
    }

    [Then(@"^l'agent ne gère pas « (.+) »$")]
    public async Task ManagesNot(string api) => Assert.Empty(RightsOf(await AgentAsync()).ManageableTeamSpaces(new ApiName(api)));

    [Then(@"^l'agent n'administre ni les rôles de l'espace, ni l'instance$")]
    public async Task AdministersNoSpaceNorInstance()
    {
        Assert.Empty(RightsOf(await AgentAsync()).AdministeredTeamSpaces());
        await AdministersNoInstance();
    }

    [Then(@"^l'agent (lit|ne lit pas) l'administration (de « .+ »|des rôles)$")]
    public async Task ReadsTheAdministration(string reads, string what)
    {
        var rights = RightsOf(await AgentAsync());
        var refused = Record.Exception(() => rights.RequireGivenToAdminister(ChargeOf(what is "des rôles" ? "les rôles" : what[3..]).Api));
        Assert.Equal(reads is "lit" ? null : typeof(AgentMayNotAdministerException), refused?.GetType());
    }

    [Then(@"^Inès lit que l'agent gère les rôles jusqu'au « (.+) »$")]
    public async Task ReadsTheRolesUntil(string day) => Assert.Equal(new AgentAdministrationViewModel(null, DateOnly.Parse(day, CultureInfo.InvariantCulture)), await ShownAsync());

    [When(@"^l'agent attend de nouveau, et Inès le connecte pour lire payments-team$")]
    public async Task ConnectsAgain()
    {
        await Waits(agent.Client, agent.Person);
        await ConnectAsync(null);
    }

    // Refused before anything is read: no store is given.
    [When(@"^l'agent veut rendre privée « (.+) »$")]
    public async Task WantsToHide(string api)
    {
        var rights = RightsOf(await AgentAsync());
        await TryAsync(() => new ChooseApiVisibilityUseCase(null!, null!, clock, rights)
            .HandleAsync(new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(api), ApiVisibility.Private, agent.Person), Stop));
    }

    [When(@"^l'agent veut annoncer la fin d'une version de « (.+) »$")]
    public async Task WantsToEnd(string api)
    {
        var rights = RightsOf(await AgentAsync());
        await TryAsync(() => new AnnounceServiceEndUseCase(null!, null!, clock, rights)
            .HandleAsync(new AnnounceServiceEndCommand(new AnnouncementId(Guid.NewGuid()), new ApiName(api), new ServiceEnd(new ApiVersion("1.0.0"), new DateOnly(2027, 8, 31))), Stop));
    }

    [When(@"^l'agent veut donner un rôle dans payments-team$")]
    public async Task WantsToGiveARole()
    {
        var rights = RightsOf(await AgentAsync());
        await TryAsync(() => new DecideSpaceRoleUseCase(null!, clock, rights)
            .HandleAsync(new DecideSpaceRoleCommand(NewId(), Payments, new RoleChoice(AddressOf("Lina"), SpaceRole.Reader), agent.Person), Stop));
    }

    [Given(@"^le journal est relu$")]
    public void IsReadAgain() => before = Kept;

    [Then(@"^une personne lit toute administration$")]
    public void PersonReads()
    {
        var rights = RightsOf(Person("Inès"));
        rights.RequireGivenToAdminister(null);
        rights.RequireGivenToAdminister(new ApiName("cart-api"));
    }

    [Then(@"^l'agent n'administre pas l'instance$")]
    public async Task AdministersNoInstance() => Assert.False(RightsOf(await AgentAsync()).AdministersTheInstance());

    [Then(@"^l'agent administre les rôles de payments-team seul$")]
    public async Task AdministersTheRoles()
    {
        Assert.Null(refusal);
        var rights = RightsOf(await AgentAsync());
        rights.RequireTokenPermission(TokenAbility.Administration);
        Assert.Equal([Payments], rights.AdministeredTeamSpaces());
    }

    [Then(@"^l'agent ne propose toujours pas$")]
    public async Task ProposesNot()
    {
        var rights = RightsOf(await AgentAsync());
        Assert.Throws<AgentMayNotProposeException>(() => rights.RequireChange(Payments));
    }

    [Then(@"^l'agent lit toujours payments-team$")]
    public async Task Reads() => RightsOf(await AgentAsync()).RequireTokenPermission(TokenAbility.Reading);

    [Then(@"^Inès lit que l'agent gère « (.+) » jusqu'au « (.+) »$")]
    public async Task ReadsUntil(string api, string day) => Assert.Equal(new AgentAdministrationViewModel(api, DateOnly.Parse(day, CultureInfo.InvariantCulture)), await ShownAsync());

    [Then(@"^Inès lit que l'agent n'administre rien$")]
    public async Task ReadsNothing() => Assert.Null(await ShownAsync());

    [Then(@"^c'est refusé avec « (.+) »$")]
    public void IsRefused(string reason) => Assert.Equal(reason + "Exception", refusal?.GetType().Name);

    [Then(@"^le journal ne garde rien de plus$")]
    public void KeepsNothing()
    {
        Assert.Null(refusal);
        Assert.Equal(before, Kept);
    }

    [Then(@"^la page propose à (\S+) pour payments-team les API « (.*) » et (pas les rôles|les rôles)$")]
    public async Task Offers(string person, string offered, string withRoles)
    {
        var page = await new ListWaitingAgentsUseCase(journal, apis, SignedIn(Person(person)), clock, RightsOf(Person(person))).HandleAsync(Stop);
        var space = page.Spaces.Single(one => one.Id == Payments.Value);
        Assert.Equal((offered.Trim(), withRoles is "les rôles"), (string.Join(", ", space.ManagedApis), space.ManagesRoles));
    }

    [Then(@"^l'agent ne crée, ne liste et ne révoque aucun jeton$")]
    public async Task TouchesNoToken()
    {
        var identity = await AgentAsync();
        Assert.Null(SignedIn(identity).Read());
        Assert.Throws<AgentNotAcceptedException>(() => RightsOf(identity).RequireTokenPermission(null));
    }

    [Then(@"^l'agent ne valide rien$")]
    public async Task ReviewsNothing()
    {
        var rights = RightsOf(await AgentAsync());
        Assert.Throws<ReviewNeedsAPersonException>(rights.RequireReviewer);
    }

    [Then(@"^un appel qui (administre|propose) est gardé (?:avec le droit « administration »|sans droit)$")]
    public async Task KeepsTheRight(string call)
    {
        var (needed, kept) = call is "administre" ? (TokenAbility.Administration, TokenAbility.Administration) : (TokenAbility.Generation, (TokenAbility?)null);
        Assert.Equal(kept, AgentResult.Of(await GivenAsync(), needed, AgentOutcome.Done).Right);
    }

    private static AgentCharge ChargeOf(string what) => what is "les rôles" ? AgentCharge.Roles : AgentCharge.On(new ApiName(what.Trim('«', '»', ' ')));

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private PersonAgent Named() => new(new PersonId(Issuer, agent.Person), AgentClient.Named(agent.Client)!);

    private AgentReference Reference() => AgentReference.Of(Named());

    private Task ConnectAsync(AdministrationGiven? administration)
    {
        var person = Person(agent.Person);
        return new ConnectAgentUseCase(journal, apis, SignedIn(person), clock, RightsOf(person))
            .HandleAsync(new ConnectAgentCommand(NewId(), Named().Client, Payments, MayPropose: false) { Administration = administration }, Stop);
    }

    private Task GiveAsync(ClaimsPrincipal by, AgentCharge charge, int days) => TryAsync(() => new GiveAgentAdministrationUseCase(journal, apis, SignedIn(by), clock, RightsOf(by))
        .HandleAsync(new GiveAgentAdministrationCommand(NewId(), Reference(), new AdministrationGiven(charge, days)), Stop));

    private Task WithdrawAsync(ClaimsPrincipal by) => TryAsync(() => new WithdrawAgentAdministrationUseCase(journal, SignedIn(by), clock, RightsOf(by))
        .HandleAsync(new WithdrawAgentAdministrationCommand(NewId(), Reference()), Stop));

    private async Task TryAsync(Func<Task> act) => refusal = await Record.ExceptionAsync(act);

    private async Task<AgentAdministrationViewModel?> ShownAsync()
    {
        var uses = new AgentUses(new RememberedTokenUses(new FileTokenUses(directory, "agent-uses"), Assert.Fail));
        return Assert.Single((await new ListMyAgentsUseCase(journal, uses, SignedIn(Person("Inès")), clock).HandleAsync(Stop)).Agents).Rights.Administration;
    }

    /// <summary>What the agent was given and still counts when it calls.</summary>
    private Task<Domain.Access.AgentRights> GivenAsync() =>
        new IdentifyAgentUseCase(journal, clock).HandleAsync(new IdentifyAgentQuery(new PersonId(Issuer, agent.Person), Reference()), Stop);

    /// <summary>The identity of the next call of the agent.</summary>
    private async Task<ClaimsPrincipal> AgentAsync() => UserAuthorizationModule.AgentOf(Person(agent.Person), await GivenAsync());

    private ClaimsPrincipal Person(string name) => new(new ClaimsIdentity(
        [
            new("iss", Issuer), new("sub", name), new("name", name), .. name == "Nadia" ? [new Claim(ClaimsUserAuthorization.GroupsClaim, "foundry-admins")] : Array.Empty<Claim>(),
            new(ClaimsUserAuthorization.EmailClaim, AddressOf(name).Value), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true"), .. claimed,
        ],
        "test", "name", ClaimsUserAuthorization.GroupsClaim));

    private PersonSignedIn SignedIn(ClaimsPrincipal user) => new(() => user, () => clock.Now, RightsOf(user), clock);

    private ClaimsUserAuthorization RightsOf(ClaimsPrincipal user) => new(
        () => user, new InstanceAdministrators("foundry-admins", []), () => PartnerCompanies.None, () => InstanceRights.Of(InstanceRoles.Of(
            [.. roles.GroupBy(role => role.Key.Space).Select(space => Domain.Access.SpaceRoles.Of(
                space.Key, [.. space.Select(role => new RoleDecision(new RoleChange(AddressOf(role.Key.Person), new RoleReplacement(null, role.Value)), Decided))]))]),
            [Domain.Access.ApiRights.Of(Payments, [new ApiRightDecision(
                new ApiRightChange(new HeldApi(AddressOf("Karim"), new ApiName("refunds-api")), new ApiRightReplacement(null, ApiRight.Manage)), Decided)])]));

    private static PersonEmail AddressOf(string name) => PersonEmail.Named(name.Replace('è', 'e').ToLowerInvariant() + "@acme.example")!;

    /// <summary>The APIs of the two team spaces, which everyone sees.</summary>
    private sealed class OwnedApis : ISpaceApis
    {
        public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ApiName>>(space == Payments ? [new("cart-api"), new("refunds-api")] : [new("orders-api")]);

        public Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<ApiName>>(new HashSet<ApiName>());
    }
}
