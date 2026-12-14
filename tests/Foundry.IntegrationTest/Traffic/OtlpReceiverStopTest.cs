using Foundry.Api.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The clean stop of the OTLP receiver (FR-102, FR-103). A host stops its services twice at once: the test factory stops
/// it, and the entry point, woken by that stop, stops it again. The last counts are written once, and no stop returns
/// while they are being written: whoever stopped the host may then remove the folder of the counts.
/// </summary>
public sealed class OtlpReceiverStopTest
{
    private static readonly TeamSpaceId OrdersTeam = new("orders-team");
    private static readonly TimeSpan WaitAtMost = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Two_stops_at_once_write_the_last_counts_once_and_neither_returns_while_they_are_written()
    {
        var token = TestContext.Current.CancellationToken;
        using var writes = new HeldWrites();
        await using var host = new HeldWritesHost(writes);
        host.Export(OrdersTeam.Value, "orders-service", TrafficCall.Get("/orders/42", "{\"id\":42}"));
        var receiver = host.Services.GetRequiredService<OtlpReceiver>();

        var first = receiver.StopAsync(token);
        var second = receiver.StopAsync(token);
        await writes.Writing.WaitAsync(WaitAtMost, token);
        var returnedWhileWriting = first.IsCompleted || second.IsCompleted;
        writes.Release();
        await Task.WhenAll(first, second);

        Assert.False(returnedWhileWriting);
        Assert.Equal(1, writes.Count());
        Assert.Single(host.Services.GetRequiredService<IReplicaTrafficCountsRepository>().AllIn(OrdersTeam));
    }

    /// <summary>The traffic host whose counts are written through <see cref="HeldWrites"/>.</summary>
    private sealed class HeldWritesHost(HeldWrites writes) : TrafficSourcesHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                var files = services.Last(service => service.ServiceType == typeof(IReplicaTrafficCountsRepository));
                services.AddSingleton<IReplicaTrafficCountsRepository>(provider =>
                    writes.Over((IReplicaTrafficCountsRepository)files.ImplementationFactory!(provider)));
            });
        }
    }

    /// <summary>
    /// The counts files, every write counted; the first write holds until the test releases it, so that the test sees
    /// what the stops do while the last counts are being written.
    /// </summary>
    private sealed class HeldWrites : IReplicaTrafficCountsRepository, IDisposable
    {

        public ValueTask<ReplicaTrafficCounts?> FindAsync(TeamSpaceId teamSpaceId, ReplicaId replica, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Find(teamSpaceId, replica));

        public ValueTask<IReadOnlyList<ReplicaTrafficCounts>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(AllIn(teamSpaceId));

        public ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => ValueTask.FromResult(TeamSpaces());

        public ValueTask SaveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
        {
            Save(counts);
            return ValueTask.CompletedTask;
        }

        public ValueTask RemoveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
        {
            Remove(counts);
            return ValueTask.CompletedTask;
        }
        private readonly TaskCompletionSource writing = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ManualResetEventSlim released = new();
        private IReplicaTrafficCountsRepository files = null!;
        private int written;

        /// <summary>Completes when the first write begins.</summary>
        public Task Writing => writing.Task;

        public HeldWrites Over(IReplicaTrafficCountsRepository counts)
        {
            files = counts;
            return this;
        }

        public void Release() => released.Set();

        /// <summary>How many times counts were written.</summary>
        public int Count() => Volatile.Read(ref written);

        public ReplicaTrafficCounts? Find(TeamSpaceId teamSpaceId, ReplicaId replica) => files.Find(teamSpaceId, replica);

        public IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId) => files.AllIn(teamSpaceId);

        public IReadOnlySet<TeamSpaceId> TeamSpaces() => files.TeamSpaces();

        public void Save(ReplicaTrafficCounts counts)
        {
            if (Interlocked.Increment(ref written) == 1)
            {
                writing.TrySetResult();
                released.Wait(WaitAtMost);
            }

            files.Save(counts);
        }

        public void Remove(ReplicaTrafficCounts counts) => files.Remove(counts);

        public void Dispose() => released.Dispose();
    }
}
