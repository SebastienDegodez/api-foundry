using System.Collections.Concurrent;
using Foundry.Api.Traffic;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Traffic;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// A stop that comes while a ten-minute pass of the OTLP receiver is forgetting expired traffic (FR-102, FR-103): the stop
/// waits for that pass, then writes the last count, and no pass counts after it. The pass is the receiver's own, moved by
/// the test clock; its forgetting is held until the test releases it. While Microcks does not answer, only that last count
/// writes.
/// </summary>
public sealed class OtlpPassDuringStopTest
{
    private static readonly TeamSpaceId OrdersTeam = new("orders-team");
    private static readonly TimeSpan WaitAtMost = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task A_stop_waits_for_the_pass_under_way_and_no_pass_counts_after_the_last_count()
    {
        var token = TestContext.Current.CancellationToken;
        var clock = new ManualClock(DateTimeOffset.UtcNow);
        var trail = new PassTrail();
        await using var host = new PassHost(clock, trail);
        host.Export(OrdersTeam.Value, "orders-service", TrafficCall.Get("/orders/42", "{\"id\":42}"));
        var receiver = host.Services.GetRequiredService<OtlpReceiver>();

        clock.MoveTo(clock.GetUtcNow() + TimeSpan.FromMinutes(10));
        await trail.Forgetting.Task.WaitAsync(WaitAtMost, token);

        var stop = receiver.StopAsync(token);
        await Task.Delay(TimeSpan.FromMilliseconds(300), token);
        Assert.False(stop.IsCompleted);

        trail.Forgotten.TrySetResult();
        await stop.WaitAsync(WaitAtMost, token);
        clock.MoveTo(clock.GetUtcNow() + TimeSpan.FromMinutes(10));

        Assert.Equal(["counted", "forgot", "counted"], trail.Steps.ToArray());
    }

    [Fact]
    public async Task While_Microcks_does_not_answer_a_pass_writes_no_count_and_the_last_count_of_the_stop_does()
    {
        var token = TestContext.Current.CancellationToken;
        var clock = new ManualClock(DateTimeOffset.UtcNow);
        var trail = new PassTrail();
        await using var host = new PassHost(clock, trail, new SilentMicrocks());
        host.Export(OrdersTeam.Value, "orders-service", TrafficCall.Get("/orders/42", "{\"id\":42}"));
        var receiver = host.Services.GetRequiredService<OtlpReceiver>();
        var counts = host.Services.GetRequiredService<IReplicaTrafficCountsRepository>();

        clock.MoveTo(clock.GetUtcNow() + TimeSpan.FromMinutes(10));
        await trail.Forgetting.Task.WaitAsync(WaitAtMost, token);
        var afterThePass = await counts.AllInAsync(OrdersTeam, token);
        trail.Forgotten.TrySetResult();
        await receiver.StopAsync(token).WaitAsync(WaitAtMost, token);

        Assert.Empty(afterThePass);
        Assert.Single(await counts.AllInAsync(OrdersTeam, token));
    }

    /// <summary>A configured Microcks that does not answer.</summary>
    private sealed class SilentMicrocks : IMicrocksContractsGateway
    {
        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) => throw new MicrocksUnavailableException();

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) => throw new MicrocksUnavailableException();

        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => throw new MicrocksUnavailableException();
    }

    /// <summary>What the pass and the stop did, in order, and the two holds the test uses.</summary>
    private sealed class PassTrail
    {
        public ConcurrentQueue<string> Steps { get; } = new();

        /// <summary>Completes when a team space's expired traffic is being forgotten.</summary>
        public TaskCompletionSource Forgetting { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completed by the test: the forgetting goes on.</summary>
        public TaskCompletionSource Forgotten { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>The host whose clock is the test's, whose exchange log holds its forgetting and whose counts are recorded.</summary>
    private sealed class PassHost(ManualClock clock, PassTrail trail, IMicrocksContractsGateway? microcks = null) : TrafficSourcesHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
                if (microcks is not null)
                {
                    services.AddSingleton(microcks);
                }

                var log = services.Last(service => service.ServiceType == typeof(IExchangeLog));
                services.AddSingleton<IExchangeLog>(provider => new HeldForgetting((IExchangeLog)Inner(log, provider), trail));
                var observed = services.Last(service => service.ServiceType == typeof(IObservedExchanges));
                services.AddSingleton<IObservedExchanges>(provider => new CountedPasses((IObservedExchanges)Inner(observed, provider), trail));
            });
        }
    }

    /// <summary>The service the registration replaced, built as the registration builds it.</summary>
    private static object Inner(ServiceDescriptor registration, IServiceProvider provider) =>
        registration.ImplementationFactory is { } factory
            ? factory(provider)
            : ActivatorUtilities.CreateInstance(provider, registration.ImplementationType!);

    /// <summary>The exchange log, its forgetting of a team space held until the test releases it.</summary>
    private sealed class HeldForgetting(IExchangeLog inner, PassTrail trail) : IExchangeLog
    {
        public void Append(TeamSpaceId teamSpaceId, Foundry.Domain.Traffic.ReceivedTraffic traffic) => inner.Append(teamSpaceId, traffic);

        public TrafficHistory History(TeamSpaceId teamSpaceId) => inner.History(teamSpaceId);

        public void ForgetBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept) => inner.ForgetBefore(teamSpaceId, oldestKept);

        public DateTimeOffset? CompleteSince(TeamSpaceId teamSpaceId) => inner.CompleteSince(teamSpaceId);

        public IReadOnlySet<TeamSpaceId> TeamSpaces() => inner.TeamSpaces();

        public ValueTask AppendAsync(TeamSpaceId teamSpaceId, Foundry.Domain.Traffic.ReceivedTraffic traffic, CancellationToken cancellationToken) =>
            inner.AppendAsync(teamSpaceId, traffic, cancellationToken);

        public ValueTask<TrafficHistory> HistoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            inner.HistoryAsync(teamSpaceId, cancellationToken);

        public async ValueTask ForgetBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken)
        {
            trail.Forgetting.TrySetResult();
            await trail.Forgotten.Task.WaitAsync(cancellationToken);
            await inner.ForgetBeforeAsync(teamSpaceId, oldestKept, cancellationToken);
            trail.Steps.Enqueue("forgot");
        }

        public ValueTask<DateTimeOffset?> CompleteSinceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            inner.CompleteSinceAsync(teamSpaceId, cancellationToken);

        public ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) =>
            inner.TeamSpacesAsync(cancellationToken);
    }

    /// <summary>
    /// The observed exchanges, each counting pass recorded in the trail: a pass reads the team spaces it counts first, so
    /// the trail shows every pass, whether or not a count wrote anything.
    /// </summary>
    private sealed class CountedPasses(IObservedExchanges inner, PassTrail trail) : IObservedExchanges
    {
        public ValueTask<IReadOnlyList<ObservedExchange>> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            inner.ListAsync(teamSpaceId, cancellationToken);

        public ValueTask<IReadOnlyList<ReceivedExchange>> ReceivedAfterAsync(
            TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted, CancellationToken cancellationToken) =>
            inner.ReceivedAfterAsync(teamSpaceId, lastCounted, cancellationToken);

        public ValueTask<DateTimeOffset> OldestKeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            inner.OldestKeptAsync(teamSpaceId, cancellationToken);

        public ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
        {
            trail.Steps.Enqueue("counted");
            return inner.TeamSpacesAsync(cancellationToken);
        }
    }
}
