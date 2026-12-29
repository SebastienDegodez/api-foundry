using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Reqnroll;

// Bindings of agent-connection.feature (PRD-access, A6.5): the steps of the agents are kept in the real file; a person and an agent are each
// read from the claims of their identity, with the roles in force when they ask, as a request does.
namespace Foundry.UnitTest.AgentRights;

[Binding]
[Scope(Tag = "agent-connection")]
public sealed class AgentConnectionSteps : IDisposable
{
    private const string Issuer = "https://sso.acme.example";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly DateTimeOffset Morning = new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-agents-").FullName;
    private readonly PassTime clock = new() { Now = Morning };
    private readonly AgentJournal journal;
    private readonly HashSet<string> groups = [];
    private Exception? refusal;

    public AgentConnectionSteps() => journal = new AgentJournal(new FileAgentLines(directory), reason => Assert.Fail(reason));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^Karim, connecté à la page web$")]
    public void Karim() => groups.UnionWith(["payments-team", "checkout", "loyalty"]);

    [Given(@"^l'agent « (.+) » (?:de |d')(Karim|Omar) qui attend$")]
    [When(@"^l'agent « (.+) » de (Karim) se présente$")]
    public Task Presents(string client, string person) =>
        new PresentAgentUseCase(journal, clock, RightsOf(Person())).HandleAsync(new PresentAgentCommand(NewId(), AgentOf(person, client)), Token);

    [Given(@"^l'agent « (.+) » connecté pour (lire|proposer dans) « (.+) »$")]
    public async Task Connected(string client, string ability, string space)
    {
        await Presents(client, "Karim");
        await ConnectAsync(Person(), client, space, ability is not "lire");
    }

    [When(@"^Karim le connecte pour (lire|proposer) dans « (.+) »$")]
    public Task Connects(string ability, string space) => TryAsync(() => ConnectAsync(Person(), "claude-code", space, ability is "proposer"));

    [When(@"^Karim le connecte pour lire « (.+) »$")]
    public Task ConnectsToRead(string space) => Connects("lire", space);

    [When(@"^l'agent se connecte lui-même pour lire « (.+) »$")]
    public Task ConnectsItself(string space) => TryAsync(() => ConnectAsync(
        UserAuthorizationModule.AgentOf(Person(), new TokenScope(Payments, TokenAbility.Reading)), "claude-code", space, mayPropose: false));

    [Given(@"^Karim refuse l'agent « (.+) »$")]
    [When(@"^Karim refuse l'agent « (.+) »$")]
    public Task Refuses(string client) =>
        new RefuseAgentUseCase(journal, SignedIn(Person()), clock, RightsOf(Person())).HandleAsync(new RefuseAgentCommand(NewId(), AgentClient.Named(client)!), Token);

    [When(@"^Karim quitte payments-team$")]
    public void Leaves()
    {
        groups.Remove("payments-team");
    }

    [When(@"^une heure passe$")]
    public void AnHourPasses() => clock.Now += AgentConnections.LongestWait;

    [Then(@"^la page montre à Karim l'agent « (.+) »$")]
    public async Task Shows(string client) => Assert.Equal([client], (await PageAsync()).Agents.Select(agent => agent.Client));

    [Then(@"^la page ne montre à Karim aucun agent$")]
    public async Task ShowsNone() => Assert.Empty((await PageAsync()).Agents);

    [Then(@"^la page sait qu'un agent de Karim est connecté$")]
    public async Task KnowsOneIsConnected() => Assert.True((await PageAsync()).HasConnected);

    [Then(@"^elle lui propose les espaces « (.+) »$")]
    public async Task Offers(string spaces) =>
        Assert.Equal(spaces, string.Join(", ", (await PageAsync()).Spaces.Select(space => space.MayPropose ? space.Id : space.Id + " (lecture)")));

    [Then(@"^l'agent « (.+) » n'est pas connecté$")]
    public Task IsNotConnected(string client) => Assert.ThrowsAsync<AgentNotConnectedException>(() => AgentAsync(client));

    [Then(@"^l'agent « (.+) » lit payments-team$")]
    public async Task Reads(string client)
    {
        var agent = await AgentAsync(client);
        agent.RequireTokenPermission(TokenAbility.Reading);
        agent.RequireTeamMember(Payments);
        Assert.Equal(Payments, agent.ConsentedTeamSpace());
    }

    [Then(@"^proposer pour payments-team lui est refusé avec « (.+) »$")]
    public async Task MayNotPropose(string reason)
    {
        var agent = await AgentAsync("claude-code");
        Assert.Equal(reason, Assert.Throws<AgentMayNotProposeException>(() => agent.RequireChange(Payments)).Message);
        Assert.Throws<AgentMayNotProposeException>(() => agent.RequireTokenPermission(TokenAbility.Generation));
        Assert.Empty(agent.ChangeableTeamSpaces());
    }

    [Then(@"^ce qui n'est pas ouvert aux agents lui est refusé avec « (.+) »$")]
    public async Task IsNotAccepted(string reason)
    {
        var agent = await AgentAsync("claude-code");
        Assert.Equal(reason, Assert.Throws<AgentNotAcceptedException>(() => agent.RequireTokenPermission(null)).Message);
    }

    [Then(@"^il propose pour payments-team$")]
    public async Task Proposes()
    {
        var agent = await AgentAsync("claude-code");
        agent.RequireTokenPermission(TokenAbility.Generation);
        agent.RequireChange(Payments);
        agent.RequireChange(Payments, new ApiName("cart-api"));
    }

    [Then(@"^il ne valide rien et n'administre rien$")]
    public async Task DecidesNothing()
    {
        var agent = await AgentAsync("claude-code");
        Assert.Throws<ReviewNeedsAPersonException>(agent.RequireReviewer);
        Assert.Throws<NotAnAdministratorException>(agent.RequireAdministrator);
        Assert.Empty(agent.AdministeredTeamSpaces());
        Assert.Empty(agent.ManageableTeamSpaces(new ApiName("cart-api")));
    }

    [Then(@"^l'agent « (.+) » ne lit pas checkout, dont Karim est pourtant membre$")]
    public async Task ReadsNoOtherSpace(string client)
    {
        RightsOf(Person()).RequireTeamMember(Checkout);
        var agent = await AgentAsync(client);
        Assert.Equal([Payments], agent.TeamSpaces());
        Assert.Throws<NotATeamSpaceMemberException>(() => agent.RequireTeamMember(Checkout));
    }

    [Then(@"^l'agent « (.+) » n'y peut plus rien$")]
    public async Task DoesNothingMore(string client)
    {
        var agent = await AgentAsync(client);
        Assert.Empty(agent.TeamSpaces());
        Assert.Throws<AgentSpaceClosedException>(() => agent.RequireTokenPermission(TokenAbility.Reading));
        Assert.Throws<NotATeamSpaceMemberException>(() => agent.RequireChange(Payments));
    }

    [Then(@"^c'est refusé avec « (.+) »$")]
    public void IsRefused(string reason) => Assert.Equal(reason + "Exception", refusal?.GetType().Name);

    [Then(@"^une seule demande est gardée$")]
    public async Task IsKeptOnce() => Assert.Single(await File.ReadAllLinesAsync(Path.Combine(directory, ".access", "agents.jsonl"), Token));

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static PersonAgent AgentOf(string person, string client) => new(new PersonId(Issuer, person), AgentClient.Named(client)!);

    private Task ConnectAsync(ClaimsPrincipal by, string client, string space, bool mayPropose) =>
        new ConnectAgentUseCase(journal, SignedIn(by), clock, RightsOf(by))
            .HandleAsync(new ConnectAgentCommand(NewId(), AgentClient.Named(client)!, new TeamSpaceId(space), mayPropose), Token);

    private Task<WaitingAgentsViewModel> PageAsync() => new ListWaitingAgentsUseCase(journal, SignedIn(Person()), clock, RightsOf(Person())).HandleAsync(Token);

    /// <summary>The rights of a call of this agent, as the front of API Foundry MCP names it.</summary>
    private async Task<ClaimsUserAuthorization> AgentAsync(string client)
    {
        var named = AgentReference.Read(AgentReference.Of(AgentOf("Karim", client)).Text)!;
        var scope = await new IdentifyAgentUseCase(journal).HandleAsync(new IdentifyAgentQuery(new PersonId(Issuer, "Karim"), named), Token);
        return RightsOf(UserAuthorizationModule.AgentOf(Person(), scope));
    }

    private async Task TryAsync(Func<Task> act) => refusal = await Record.ExceptionAsync(act);

    private ClaimsPrincipal Person() => new(new ClaimsIdentity(
        [new("iss", Issuer), new("sub", "Karim"), new("name", "Karim"), .. groups.Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group))],
        "test", "name", ClaimsUserAuthorization.GroupsClaim));

    private PersonSignedIn SignedIn(ClaimsPrincipal user) => new(() => user, () => clock.Now, RightsOf(user), clock);

    private static ClaimsUserAuthorization RightsOf(ClaimsPrincipal user) =>
        new(() => user, new InstanceAdministrators("foundry-admins", []), () => PartnerCompanies.None, () => InstanceRights.Of(InstanceRoles.Of([Reading("loyalty")]), []));

    private static Domain.Access.SpaceRoles Reading(string space) => Domain.Access.SpaceRoles.Of(
        new TeamSpaceId(space), [new RoleDecision(new RoleChange(GroupName.Named(space)!, new RoleReplacement(null, SpaceRole.Reader)), new RoleTrace("Nadia", Morning))]);
}
