using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Reqnroll;

// Bindings of agent-history.feature (PRD-access, A6.11): the connections and the calls are kept in the real files; who reads them is read from the claims of
// their identity, as a request does.
namespace Foundry.UnitTest.AgentRights;

[Binding]
[Scope(Tag = "agent-history")]
public sealed class AgentHistorySteps : IDisposable
{
    private const string Issuer = "https://sso.acme.example";
    private const string Search = "GET /api/portal/search";

    private static readonly AgentHistoryRows All = new(0, int.MaxValue);
    private static readonly Domain.Access.AgentRights Reading = new(new TokenScope(new TeamSpaceId("payments-team"), TokenAbility.Reading), null);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-agent-history-").FullName;
    private readonly PassTime clock = new() { Now = new(2027, 1, 14, 9, 0, 0, TimeSpan.Zero) };
    private readonly AgentJournal journal;
    private readonly AgentHistoryStore history;
    private Exception? refusal;

    public AgentHistorySteps()
    {
        journal = new AgentJournal(new FileAgentLines(directory), Assert.Fail);
        history = new AgentHistoryStore(new FileAgentCallLines(directory));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^l'agent « (.+) » de Karim, connecté pour lire « payments-team »$")]
    public async Task Connected(string client)
    {
        var agent = AgentOf(client);
        await journal.RecordAsync(NewId(), held => held.Present(agent, clock.Now), Stop);
        await journal.RecordAsync(NewId(), held => held.Answer(agent, AgentAnswer.Connection(Reading), new RoleTrace("Karim", clock.Now)), Stop);
    }

    [When(@"^l'agent « (.+) » de Karim appelle Foundry$")]
    public async Task Calls(string client, DataTable calls)
    {
        foreach (var row in calls.Rows)
        {
            var at = DateTimeOffset.Parse($"{row["jour"]}T{row["heure"]}:00Z", CultureInfo.InvariantCulture);
            await CallAsync(client, new AgentAction(row["appel"], Named(row["sur quoi"])), AgentResult.Of(Reading, PersonalTokenPermissions.Read(row["droit demandé"]), row["réponse"] switch
            {
                "servi" => AgentOutcome.Done,
                "refusé" => AgentOutcome.Refused,
                _ => AgentOutcome.Failed,
            }), at);
        }
    }

    [When(@"^l'agent « (.+) » de Karim appelle Foundry (\d+) fois$")]
    public async Task CallsOften(string client, int times)
    {
        for (var call = 1; call <= times; call++)
        {
            await CallAsync(client, new AgentAction(Search, call.ToString(CultureInfo.InvariantCulture)), AgentResult.Of(Reading, TokenAbility.Reading, AgentOutcome.Done), clock.Now);
        }
    }

    [When(@"^le jour est le « (.+) »$")]
    public void DayIs(string day) => clock.Now = DateTimeOffset.Parse(day + "T09:00:00Z", CultureInfo.InvariantCulture);

    [When(@"^Karim déconnecte l'agent « (.+) »$")]
    public Task Disconnects(string client) => journal.RecordAsync(NewId(), held => held.Disconnect(AgentOf(client), new RoleTrace("Karim", clock.Now)), Stop);

    [When(@"^(Omar|Karim|Nadia|l'agent même) ouvre l'historique de l'agent « (.+) » de Karim$")]
    public async Task Opens(string who, string client) =>
        refusal = await Record.ExceptionAsync(() => ReadAsync(who is "l'agent même" ? UserAuthorizationModule.AgentOf(Person("Karim"), Reading) : Person(who), client, All));

    [Then(@"^Karim lit l'historique de l'agent « (.+) »$")]
    public async Task Reads(string client, DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["heure"], row["appel"], Named(row["sur quoi"]), row["avec le droit"], row["résultat"])),
        (await ReadAsync(Person("Karim"), client, All)).Calls.Select(call => (call.At.ToString("HH:mm", CultureInfo.InvariantCulture), call.Operation, call.Target, call.Right ?? "aucun", call.Outcome)));

    [Then(@"^Karim lit un historique vide de l'agent « (.+) »$")]
    public Task ReadsNothing(string client) => KeepsAsync(client, 0);

    [Then(@"^la page 2 de l'historique, de 2 lignes, montre les appels « (.+) » sur (\d+)$")]
    public async Task ReadsAPage(string calls, int total)
    {
        var read = await ReadAsync(Person("Karim"), "claude-code", new AgentHistoryRows(2, 2));
        Assert.Equal((calls, total), (string.Join(", ", read.Calls.Select(call => call.Target)), read.Total));
    }

    [Then(@"^l'historique de l'agent « (.+) » garde (\d+) appels$")]
    public async Task KeepsAsync(string client, int count)
    {
        var read = await ReadAsync(Person("Karim"), client, All);
        Assert.Equal((count, count), (read.Calls.Count, read.Total));
    }

    [Then(@"^le premier appel y est encore$")]
    public async Task KeepsTheFirst() => Assert.Equal("1", (await ReadAsync(Person("Karim"), "claude-code", All)).Calls[^1].Target);

    [Then(@"^« (.+) » lit (\d+) appels de l'agent « (.+) » de Karim$")]
    public async Task SomebodyReads(string who, int count, string client) => Assert.Equal(count, (await ReadAsync(Person(who), client, All)).Total);

    [Then(@"^c'est refusé avec « (.+) »$")]
    public void IsRefused(string reason) => Assert.Equal(reason + "Exception", refusal?.GetType().Name);

    private static string? Named(string cell) => cell.Length == 0 ? null : cell;

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static PersonAgent AgentOf(string client) => new(new PersonId(Issuer, "Karim"), AgentClient.Named(client)!);

    private static ClaimsPrincipal Person(string name) => new(new ClaimsIdentity(
        [new("iss", Issuer), new("sub", name), new("name", name), new(ClaimsUserAuthorization.GroupsClaim, name is "Nadia" ? "foundry-admins" : "payments-team")],
        "test", "name", ClaimsUserAuthorization.GroupsClaim));

    private Task CallAsync(string client, AgentAction action, AgentResult result, DateTimeOffset at) => new RecordAgentCallUseCase(history)
        .HandleAsync(new RecordAgentCallCommand(PassId.New(), AgentOf(client), new AgentHistoryEntry(new AgentCall(action, result), at)), Stop);

    private Task<AgentHistoryViewModel> ReadAsync(ClaimsPrincipal by, string client, AgentHistoryRows rows)
    {
        var rights = new ClaimsUserAuthorization(() => by, new InstanceAdministrators("foundry-admins", []), () => PartnerCompanies.None, () => InstanceRights.Undecided);
        return new ReadAgentHistoryUseCase(journal, history, new PersonSignedIn(() => by, () => clock.Now, rights, clock), clock, rights)
            .HandleAsync(new ReadAgentHistoryQuery(AgentReference.Of(AgentOf(client)), rows), Stop);
    }
}
