using System.Collections.Concurrent;
using Foundry.Api.Security;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.Api;

/// <summary>What is kept of the calls of the agents when the storage is slower than they are (PRD-access, A6.11).</summary>
public sealed class AgentCallRecorderTest
{
    private static readonly DateTimeOffset At = new(2027, 1, 14, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task An_agent_that_calls_without_end_loses_its_newest_calls_never_those_of_another()
    {
        var kept = new KeptCalls();
        var warned = new Warnings();
        using var recorder = new AgentCallRecorder(new RecordAgentCallUseCase(kept), TimeProvider.System, warned);
        PersonAgent flood = AgentOf("flood"), other = AgentOf("claude-code");
        recorder.KeepOf(other, CallOf(0));
        for (var call = 1; call <= 5000; call++)
        {
            recorder.KeepOf(flood, CallOf(call));
        }

        recorder.KeepOf(other, CallOf(1));
        await recorder.StartAsync(TestContext.Current.CancellationToken);
        await recorder.StopAsync(TestContext.Current.CancellationToken);

        Assert.Equal([CallOf(0), CallOf(1)], kept.Of(other));
        Assert.Equal(Enumerable.Range(1, 100).Select(CallOf), kept.Of(flood));
        Assert.Contains("too many calls wait", Assert.Single(warned.Told), StringComparison.Ordinal);
    }

    private static PersonAgent AgentOf(string client) => new(new PersonId("https://sso.acme.example", "karim"), AgentClient.Named(client)!);

    private static AgentHistoryEntry CallOf(int call) => new(new AgentCall(new AgentAction("GET /api/portal/search", null), new AgentResult(null, AgentOutcome.Done)), At.AddSeconds(call));

    private sealed class KeptCalls : IAgentHistoryGateway
    {
        private readonly ConcurrentQueue<(PersonAgent Agent, AgentHistoryEntry Entry)> kept = new();

        public IEnumerable<AgentHistoryEntry> Of(PersonAgent agent) => kept.Where(one => one.Agent == agent).Select(one => one.Entry);

        public Task KeepAsync(PersonAgent agent, AgentHistoryEntry entry, CancellationToken cancellationToken)
        {
            kept.Enqueue((agent, entry));
            return Task.CompletedTask;
        }

        public Task ForgetAsync(DateTimeOffset now, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<AgentHistoryRead> ReadAsync(PersonAgent agent, DateTimeOffset now, AgentHistoryRows rows, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class Warnings : ILogger<AgentCallRecorder>
    {
        public ConcurrentQueue<string> Told { get; } = new();

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Told.Enqueue(formatter(state, exception));
    }
}
