using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The agents of the people (A6.5) in the PostgreSQL database every replica shares, its schema applied from the chart's schema project: an agent that
/// calls two replicas at once waits once, and what its person answers on one holds on the other.
/// </summary>
public sealed class PostgresAgentTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private static readonly PersonId Karim = new("https://sso.acme.example", "karim");
    private static readonly DateTimeOffset At = new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task An_agent_that_calls_two_replicas_at_once_waits_once_and_the_connection_holds_on_both()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        IAgentConnectionJournalGateway[] replicas = [first.GetRequiredService<IAgentConnectionJournalGateway>(), second.GetRequiredService<IAgentConnectionJournalGateway>()];
        PersonAgent agent = new(Karim, AgentClient.Named("claude-code")!);
        TokenScope reading = new(new("payments-team"), TokenAbility.Reading);
        var written = 0;

        await Task.WhenAll(Enumerable.Range(0, 6).Select(turn => replicas[turn % 2].RecordAsync(NewId(), held => Counted(held.Present(agent, At)), Stop)));
        await replicas[0].RecordAsync(NewId(), held => held.Answer(agent, AgentAnswer.Connection(new AgentRights(reading, null)), new RoleTrace("Karim", At)), Stop);

        Assert.Equal(1, written);
        foreach (var replica in replicas)
        {
            Assert.Equal(reading, (await replica.ReadAsync(Stop)).RightsOf(agent)?.Scope);
        }

        AgentEntry? Counted(AgentEntry? entry)
        {
            Interlocked.Add(ref written, entry is null ? 0 : 1);
            return entry;
        }
    }

    [Fact]
    public async Task The_replicas_keep_the_last_activity_of_an_agent_once_an_hour_together()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        IAgentUsesGateway[] replicas = [first.GetRequiredService<IAgentUsesGateway>(), second.GetRequiredService<IAgentUsesGateway>()];
        PersonAgent agent = new(Karim, AgentClient.Named("claude-code")!), never = new(Karim, AgentClient.Named("assistant")!);

        await Task.WhenAll(replicas.Select(replica => replica.KeepAsync(new AgentUse(agent, At), Stop)));
        await replicas[1].KeepAsync(new AgentUse(agent, At.AddMinutes(59)), Stop);
        Assert.Equal((agent, (DateTimeOffset?)At), Told(await replicas[0].LastOfAsync([agent, never], Stop)));

        await replicas[1].KeepAsync(new AgentUse(agent, At.AddMinutes(60)), Stop);
        Assert.Equal((agent, (DateTimeOffset?)At.AddMinutes(60)), Told(await replicas[0].LastOfAsync([agent, never], Stop)));

        static (PersonAgent, DateTimeOffset?) Told(IReadOnlyDictionary<PersonAgent, DateTimeOffset?> uses) => (uses.Single().Key, uses.Single().Value);
    }

    [Fact]
    public async Task The_replicas_keep_the_calls_of_an_agent_in_one_history()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        IAgentHistoryGateway[] replicas = [first.GetRequiredService<IAgentHistoryGateway>(), second.GetRequiredService<IAgentHistoryGateway>()];
        PersonAgent agent = new(Karim, AgentClient.Named("claude-code")!);
        AgentHistoryEntry[] calls = [.. Enumerable.Range(0, 3).Select(minute => new AgentHistoryEntry(
            new AgentCall(new AgentAction("GET /api/portal/search", null), new AgentResult(TokenAbility.Reading, AgentOutcome.Refused)), At.AddMinutes(minute)))];

        for (var call = 0; call < calls.Length; call++)
        {
            await replicas[call % 2].KeepAsync(agent, calls[call], Stop);
        }

        var read = await replicas[1].ReadAsync(agent, At, new AgentHistoryRows(1, 1), Stop);
        Assert.Equal((calls[1], 3), (Assert.Single(read.Entries), read.Total));

        await replicas[0].ForgetAsync(At.AddDays(AgentHistory.DaysKept + 1), Stop);
        Assert.Equal(0, (await replicas[1].ReadAsync(agent, At, new AgentHistoryRows(0, 9), Stop)).Total);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static ServiceProvider Replica(string secret)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        return new ServiceCollection().AddAccessModule(configuration).AddPersonalTokensModule(configuration, _ => new(), _ => null).BuildServiceProvider();
    }
}
