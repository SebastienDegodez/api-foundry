using System.Globalization;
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

// Bindings of my-agents.feature (PRD-access, A6.10): the decisions and the last activities are kept in the real files; who asks is read from the
// claims of their identity, as a request does, and an agent is the identity its connection makes of its person.
namespace Foundry.UnitTest.AgentRights;

[Binding]
[Scope(Tag = "my-agents")]
public sealed class MyAgentsSteps : IDisposable
{
    private const string Issuer = "https://sso.acme.example";

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-my-agents-").FullName;
    private readonly PassTime clock = new() { Now = new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero) };
    private readonly AgentJournal journal;
    private readonly List<string> damaged = [];
    private AgentUses uses;
    private readonly Dictionary<string, HashSet<string>> groups = new()
    {
        ["Karim"] = ["payments-team", "loyalty"],
        ["Omar"] = ["payments-team"],
        ["Nadia"] = ["foundry-admins"],
    };

    private string[] before = [];
    private Exception? refusal;

    public MyAgentsSteps()
    {
        journal = new AgentJournal(new FileAgentLines(directory), Assert.Fail);
        uses = UsesTelling(Assert.Fail);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private string[] Kept => File.ReadAllLines(Path.Combine(directory, ".access", "agents.jsonl"));

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^l'agent « (.+) » (?:de |d')(Karim|Omar), connecté pour (lire|proposer dans) « (.+) »$")]
    public async Task Connected(string client, string person, string ability, string space)
    {
        clock.Now += TimeSpan.FromMinutes(1);
        await PresentsAsync(client, person);
        await new ConnectAgentUseCase(journal, new NoSpaceApis(), SignedIn(Person(person)), clock, RightsOf(Person(person)))
            .HandleAsync(new ConnectAgentCommand(NewId(), AgentClient.Named(client)!, new TeamSpaceId(space), ability is not "lire"), Stop);
        before = Kept;
    }

    [Given(@"^l'agent « (.+) » de (Karim) qui attend$")]
    [When(@"^l'agent « (.+) » de (Karim) se présente$")]
    public Task PresentsAsync(string client, string person) =>
        new PresentAgentUseCase(journal, clock, RightsOf(Person(person))).HandleAsync(new PresentAgentCommand(NewId(), AgentOf(person, client)), Stop);

    [Given(@"^Karim quitte payments-team$")]
    public void Leaves() => groups["Karim"].Remove("payments-team");

    [Given(@"^personne ne peut lire la dernière activité gardée$")]
    public void DamagesTheUse()
    {
        File.WriteAllText(Assert.Single(Directory.GetFiles(Path.Combine(directory, ".access", "agent-uses"))), "2027-01");
        uses = UsesTelling(damaged.Add);
    }

    [When(@"^Nadia ouvre la liste de l'instance sans la page web$")]
    public async Task ListsWithoutThePage()
    {
        var nadia = Person("Nadia");
        PersonSignedIn elsewhere = new(() => nadia, () => null, RightsOf(nadia), clock);
        refusal = await Record.ExceptionAsync(() => new ListInstanceAgentsUseCase(journal, uses, elsewhere, clock, RightsOf(nadia)).HandleAsync(Stop));
    }

    [Given(@"^l'agent « (.+) » de (Karim) a servi à « (.+) »$")]
    [When(@"^l'agent « (.+) » de (Karim) a servi à « (.+) »$")]
    public Task Served(string client, string person, string time) =>
        new RecordAgentUseUseCase(uses).HandleAsync(new RecordAgentUseCommand(PassId.New(), new AgentUse(AgentOf(person, client), At(time))), Stop);

    [Given(@"^Karim (retire|donne) à l'agent « (.+) » le droit de proposer$")]
    [When(@"^Karim (retire|donne) à l'agent « (.+) » le droit de proposer$")]
    public Task Changes(string change, string client) => ChangeAsync(Person("Karim"), client, change is "donne");

    [When(@"^(Omar|Nadia) retire le droit de proposer à l'agent « (.+) » de Karim$")]
    public Task ChangesSomebodyElses(string person, string client) => ChangeAsync(Person(person), client, mayPropose: false);

    [Given(@"^(Karim) déconnecte l'agent « (.+) » de Karim$")]
    [When(@"^(Karim|Nadia|Omar) déconnecte l'agent « (.+) » de Karim$")]
    public Task Disconnects(string person, string client) => DisconnectAsync(Person(person), client);

    [When(@"^l'agent « (.+) » de Karim (fait proposer|déconnecte) l'agent « (.+) »$")]
    public async Task AgentDecides(string client, string change, string other)
    {
        var agent = UserAuthorizationModule.AgentOf(Person("Karim"), await GivenAsync(client));
        await (change is "déconnecte" ? DisconnectAsync(agent, other) : ChangeAsync(agent, other, mayPropose: true));
    }

    [Then(@"^Karim voit ses agents$")]
    public async Task Sees(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["agent"], "Karim", row["espace"], row["propose"], row["dernière activité"])),
        (await MineAsync()).Agents.Select(agent => (agent.Client, agent.Person, agent.Rights.Space, agent.Rights.MayPropose ? "oui" : "non", agent.LastUseUnknown ? "inconnue" : TimeOf(agent.LastUsedAt))));

    [Then(@"^sa dernière activité est « (.+) »$")]
    public async Task LastUsed(string time)
    {
        var agent = Assert.Single((await MineAsync()).Agents);
        Assert.Equal((At(time), false), (agent.LastUsedAt, agent.LastUseUnknown));
    }

    [Then(@"^Karim ne voit que l'agent « (.+) »$")]
    public async Task SeesOnly(string client) => Assert.Equal(client, Assert.Single((await MineAsync()).Agents).Client);

    [Then(@"^Karim ne voit aucun agent$")]
    public async Task SeesNone() => Assert.Empty((await MineAsync()).Agents);

    [Then(@"^Nadia voit les agents « (.+) »$")]
    public async Task SeesAll(string agents) => Assert.Equal(
        agents, string.Join(", ", (await InstanceAsync("Nadia")).Agents.Select(agent => $"{agent.Client} {(agent.Person == "Omar" ? "d'" : "de ")}{agent.Person}")));

    [Then(@"^Karim ne voit pas la liste de l'instance$")]
    public Task SeesNotAll() => Assert.ThrowsAsync<NotAnAdministratorException>(() => InstanceAsync("Karim"));

    [Then(@"^l'agent « (.+) » de Karim lit « (.+) » et n'y propose plus$")]
    public async Task OnlyReads(string client, string space)
    {
        var agent = await AgentAsync(client);
        agent.RequireTeamMember(new TeamSpaceId(space));
        Assert.Throws<AgentMayNotProposeException>(() => agent.RequireChange(new TeamSpaceId(space)));
    }

    [Then(@"^l'agent « (.+) » de Karim propose dans « (.+) »$")]
    public async Task Proposes(string client, string space) => (await AgentAsync(client)).RequireChange(new TeamSpaceId(space));

    [Then(@"^l'agent « (.+) » de Karim n'est plus connecté$")]
    public Task IsDisconnected(string client) => Assert.ThrowsAsync<AgentNotConnectedException>(() => GivenAsync(client));

    [Then(@"^il attend Karim, sans aucun droit$")]
    public async Task Waits()
    {
        await IsDisconnected("claude-code");
        Assert.Equal("claude-code", Assert.Single((await journal.ReadAsync(Stop)).WaitingFor(new PersonId(Issuer, "Karim"), clock.Now)).Agent.Client.Id);
    }

    [Then(@"^le journal garde que « (.+) » l'a décidé$")]
    public void KeepsWho(string person) => Assert.Contains($"\"by\":\"{person}\"", Assert.Single(Kept[before.Length..]), StringComparison.Ordinal);

    [Then(@"^le journal ne garde rien de plus$")]
    public void KeepsNothing()
    {
        Assert.Null(refusal);
        Assert.Equal(before, Kept);
    }

    [Then(@"^c'est refusé avec « (.+) »$")]
    public void IsRefused(string reason) => Assert.Equal(reason + "Exception", refusal?.GetType().Name);

    private AgentUses UsesTelling(Action<string> told) => new(new RememberedTokenUses(new FileTokenUses(directory, "agent-uses"), told));

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static PersonAgent AgentOf(string person, string client) => new(new PersonId(Issuer, person), AgentClient.Named(client)!);

    private static AgentReference Named(string client) => AgentReference.Of(AgentOf("Karim", client));

    private static DateTimeOffset At(string time) => new(new DateTime(2027, 1, 12) + TimeSpan.Parse(time, CultureInfo.InvariantCulture), TimeSpan.Zero);

    private static string TimeOf(DateTimeOffset? at) => at?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "aucune";

    private Task<ConnectedAgentsViewModel> MineAsync() => new ListMyAgentsUseCase(journal, uses, SignedIn(Person("Karim")), clock).HandleAsync(Stop);

    private Task<ConnectedAgentsViewModel> InstanceAsync(string person) =>
        new ListInstanceAgentsUseCase(journal, uses, SignedIn(Person(person)), clock, RightsOf(Person(person))).HandleAsync(Stop);

    private async Task ChangeAsync(ClaimsPrincipal by, string client, bool mayPropose) => refusal = await Record.ExceptionAsync(() =>
        new ChangeAgentRightsUseCase(journal, SignedIn(by), clock, RightsOf(by)).HandleAsync(new ChangeAgentRightsCommand(NewId(), Named(client), mayPropose), Stop));

    private async Task DisconnectAsync(ClaimsPrincipal by, string client) => refusal = await Record.ExceptionAsync(() =>
        new DisconnectAgentUseCase(journal, SignedIn(by), clock, RightsOf(by)).HandleAsync(new DisconnectAgentCommand(NewId(), Named(client)), Stop));

    private Task<Domain.Access.AgentRights> GivenAsync(string client) => new IdentifyAgentUseCase(journal, clock).HandleAsync(new IdentifyAgentQuery(new PersonId(Issuer, "Karim"), Named(client)), Stop);

    /// <summary>The rights of the next call of this agent of Karim.</summary>
    private async Task<ClaimsUserAuthorization> AgentAsync(string client) => RightsOf(UserAuthorizationModule.AgentOf(Person("Karim"), await GivenAsync(client)));

    private ClaimsPrincipal Person(string name) => new(new ClaimsIdentity(
        [new("iss", Issuer), new("sub", name), new("name", name), .. groups[name].Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group))],
        "test", "name", ClaimsUserAuthorization.GroupsClaim));

    private PersonSignedIn SignedIn(ClaimsPrincipal user) => new(() => user, () => clock.Now, RightsOf(user), clock);

    private static ClaimsUserAuthorization RightsOf(ClaimsPrincipal user) => new(
        () => user, new InstanceAdministrators("foundry-admins", []), () => PartnerCompanies.None, () => InstanceRights.Of(InstanceRoles.Of([LoyaltyIsRead]), []));

    private static readonly Domain.Access.SpaceRoles LoyaltyIsRead = Domain.Access.SpaceRoles.Of(
        new TeamSpaceId("loyalty"), [new RoleDecision(new RoleChange(GroupName.Named("loyalty")!, new RoleReplacement(null, SpaceRole.Reader)), new RoleTrace("Nadia", DateTimeOffset.UnixEpoch))]);
}
