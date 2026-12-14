using System.Collections.Concurrent;
using Foundry.Api.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// A stop whose token is cancelled while the last count of the OTLP receiver is being written (FR-102, FR-103): the
/// receptions since the last pass are not counted, and the receiver says so in a warning rather than dropping them silently.
/// </summary>
public sealed class OtlpCancelledLastCountTest
{
    private static readonly TeamSpaceId OrdersTeam = new("orders-team");
    private static readonly TimeSpan WaitAtMost = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task A_last_count_cancelled_at_stop_is_logged_as_a_warning()
    {
        var token = TestContext.Current.CancellationToken;
        var writes = new HeldWrites();
        var warnings = new Warnings();
        await using var host = new CancelledHost(writes, warnings);
        host.Export(OrdersTeam.Value, "orders-service", TrafficCall.Get("/orders/42", "{\"id\":42}"));
        var receiver = host.Services.GetRequiredService<OtlpReceiver>();
        using var stopping = new CancellationTokenSource();

        var stop = receiver.StopAsync(stopping.Token);
        await writes.Writing.WaitAsync(WaitAtMost, token);
        await stopping.CancelAsync();
        await stop.WaitAsync(WaitAtMost, token);

        Assert.Contains(warnings.Written, message => message.Contains("last traffic count", StringComparison.Ordinal));
    }

    /// <summary>The warnings the receiver wrote, its category only.</summary>
    private sealed class Warnings : ILoggerProvider
    {
        public ConcurrentQueue<string> Written { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Sink(categoryName == typeof(OtlpReceiver).FullName ? this : null);

        public void Dispose()
        {
        }

        private sealed class Sink(Warnings? warnings) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => warnings is not null;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (logLevel == LogLevel.Warning)
                {
                    warnings?.Written.Enqueue(formatter(state, exception));
                }
            }
        }
    }

    private sealed class CancelledHost(HeldWrites writes, Warnings warnings) : TrafficSourcesHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureLogging(logging => logging.AddProvider(warnings));
            builder.ConfigureTestServices(services =>
            {
                var files = services.Last(service => service.ServiceType == typeof(IReplicaTrafficCountsRepository));
                services.AddSingleton<IReplicaTrafficCountsRepository>(provider =>
                    writes.Over((IReplicaTrafficCountsRepository)files.ImplementationFactory!(provider)));
            });
        }
    }

    /// <summary>The counts files, whose write holds until its token is cancelled.</summary>
    private sealed class HeldWrites : IReplicaTrafficCountsRepository
    {
        private readonly TaskCompletionSource writing = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private IReplicaTrafficCountsRepository files = null!;

        /// <summary>Completes when a write begins.</summary>
        public Task Writing => writing.Task;

        public HeldWrites Over(IReplicaTrafficCountsRepository counts)
        {
            files = counts;
            return this;
        }

        public ReplicaTrafficCounts? Find(TeamSpaceId teamSpaceId, ReplicaId replica) => files.Find(teamSpaceId, replica);

        public IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId) => files.AllIn(teamSpaceId);

        public IReadOnlySet<TeamSpaceId> TeamSpaces() => files.TeamSpaces();

        public void Save(ReplicaTrafficCounts counts) => files.Save(counts);

        public void Remove(ReplicaTrafficCounts counts) => files.Remove(counts);

        public ValueTask<ReplicaTrafficCounts?> FindAsync(TeamSpaceId teamSpaceId, ReplicaId replica, CancellationToken cancellationToken) =>
            files.FindAsync(teamSpaceId, replica, cancellationToken);

        public ValueTask<IReadOnlyList<ReplicaTrafficCounts>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            files.AllInAsync(teamSpaceId, cancellationToken);

        public ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => files.TeamSpacesAsync(cancellationToken);

        public async ValueTask SaveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
        {
            writing.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        public ValueTask RemoveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken) => files.RemoveAsync(counts, cancellationToken);
    }
}
