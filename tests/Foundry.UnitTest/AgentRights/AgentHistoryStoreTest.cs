using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.AgentRights;

/// <summary>The calls of the agents (A6.11), in the files the replicas share and in the SQLite database of the state, which answer the same.</summary>
public sealed class AgentHistoryStoreTest : IDisposable
{
    private static readonly DateTimeOffset At = new(2027, 1, 14, 23, 59, 0, TimeSpan.Zero);
    private static readonly AgentHistoryRows All = new(0, int.MaxValue);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-agent-calls-").FullName;
    private string? database;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task Each_agent_has_its_calls_the_last_first_across_the_days(string mode)
    {
        PersonAgent claude = AgentOf("claude-code"), other = AgentOf("recette");
        AgentHistoryEntry[] calls = [CallOf("first", null, At), CallOf("second", TokenAbility.Reading, At), CallOf("third", TokenAbility.Generation, At.AddMinutes(1))];
        foreach (var call in calls)
        {
            await StoreOf(mode).KeepAsync(claude, call, Stop);
        }

        await StoreOf(mode).KeepAsync(other, calls[0], Stop);

        var all = await StoreOf(mode).ReadAsync(claude, At, All, Stop);
        var second = await StoreOf(mode).ReadAsync(claude, At, new AgentHistoryRows(1, 1), Stop);
        var oldest = await StoreOf(mode).ReadAsync(claude, At, new AgentHistoryRows(2, 5), Stop);
        Assert.Equal((calls[0], 3), (Assert.Single(oldest.Entries), oldest.Total));
        Assert.Empty((await StoreOf(mode).ReadAsync(claude, At, new AgentHistoryRows(int.MaxValue, 5), Stop)).Entries);
        Assert.Equal(calls.Reverse(), all.Entries);
        Assert.Equal((calls[1], 3), (Assert.Single(second.Entries), second.Total));
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_old_calls_of_every_agent_are_forgotten_whether_it_still_calls_or_not(string mode)
    {
        PersonAgent gone = AgentOf("gone"), claude = AgentOf("claude-code");
        await StoreOf(mode).KeepAsync(gone, CallOf("old", null, At), Stop);
        await StoreOf(mode).KeepAsync(claude, CallOf("in time", null, At.AddDays(AgentHistory.DaysKept)), Stop);
        Assert.Equal(1, (await StoreOf(mode).ReadAsync(gone, At, All, Stop)).Total);

        await new ForgetAgentCallsUseCase(StoreOf(mode), new PassTime { Now = At.AddDays(AgentHistory.DaysKept) }).HandleAsync(new ForgetAgentCallsCommand(PassId.New()), Stop);
        Assert.Equal(1, (await StoreOf(mode).ReadAsync(gone, At, All, Stop)).Total);
        await StoreOf(mode).ForgetAsync(At.AddDays(AgentHistory.DaysKept + 1), Stop);

        // Read as if it were still that day: nothing is left of it.
        Assert.Equal(0, (await StoreOf(mode).ReadAsync(gone, At, All, Stop)).Total);
        Assert.Equal(1, (await StoreOf(mode).ReadAsync(claude, At, All, Stop)).Total);
    }

    [Theory]
    [InlineData("nothing readable")]
    [InlineData("""{"operation":"GET /api/portal/search","outcome":"done"}""")]
    [InlineData("""{"at":"2027-01-14T23:59:00Z","outcome":"done"}""")]
    [InlineData("""{"at":"2027-01-14T23:59:00Z","operation":"GET /api/portal/search","outcome":"perhaps"}""")]
    [InlineData("""{"at":"yesterday","operation":"GET /api/portal/search","outcome":"done"}""")]
    public async Task A_call_nobody_can_read_is_told_rather_than_left_out(string damage)
    {
        await StoreOf("file").KeepAsync(AgentOf("claude-code"), CallOf("first", null, At), Stop);
        var file = Assert.Single(Directory.GetFiles(Path.Combine(folder, ".access", "agent-calls"), "2027-01-14.jsonl", SearchOption.AllDirectories));
        await File.AppendAllTextAsync(file, damage + "\n", Stop);

        await Assert.ThrowsAsync<AgentHistoryUnreadableException>(() => StoreOf("file").ReadAsync(AgentOf("claude-code"), At, All, Stop));
    }

    [Fact]
    public async Task A_database_that_does_not_answer_is_told()
    {
        var store = StoreOf("sqlite");
        SqliteSchema.Execute(database!, "DROP TABLE agent_calls");

        await Assert.ThrowsAsync<AgentHistoryUnreadableException>(() => store.ReadAsync(AgentOf("claude-code"), At, All, Stop));
    }

    private static PersonAgent AgentOf(string client) => new(new PersonId("https://sso.acme.example", "karim"), AgentClient.Named(client)!);

    private static AgentHistoryEntry CallOf(string target, TokenAbility? right, DateTimeOffset at) =>
        new(new AgentCall(new AgentAction("GET /api/portal/search", target), new AgentResult(right, AgentOutcome.Done)), at);

    private AgentHistoryStore StoreOf(string mode) => new(mode == "file"
        ? new FileAgentCallLines(folder)
        : new DatabaseAgentCallLines(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder))));
}
