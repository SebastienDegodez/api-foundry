using Foundry.Api.Proposals;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Proposal;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Foundry.IntegrationTest.ProposalPurge;

/// <summary>
/// The purge in the host (EP-015): the proposal kept by the registered store, submitted a year ago, is forgotten after a
/// tick; with <c>foundry.proposals.purge-interval</c> at <c>PT0S</c> the service is there and does nothing.
/// </summary>
public sealed class ProposalPurgeHostTest
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task An_expired_proposal_is_forgotten_after_a_tick()
    {
        await using var host = new LongAgoHost("PT0.2S");
        await Proposals.Seed(host.Services);
        var kept = host.Services.GetRequiredService<IKeptProposalsGateway>();
        Assert.Contains(host.Services.GetServices<IHostedService>(), service => service is ExpiredProposalsPurge);

        using var cancelling = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancelling.CancelAfter(Patience);
        while ((await kept.TeamSpacesAsync(TestContext.Current.CancellationToken)).Count > 0)
        {
            await Task.Delay(50, cancelling.Token);
        }

        Assert.Empty(await kept.TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_zero_interval_runs_nothing()
    {
        await using var host = new LongAgoHost("PT0S");
        await Proposals.Seed(host.Services);
        var purge = host.Services.GetServices<IHostedService>().OfType<ExpiredProposalsPurge>().Single();

        await purge.ExecuteTask!.WaitAsync(Patience, TestContext.Current.CancellationToken);
        await Task.Delay(500, TestContext.Current.CancellationToken);

        Assert.Single(await host.Services.GetRequiredService<IKeptProposalsGateway>().TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>The host whose proposal repository, replaced whole, stamps every proposal a year ago, purging at the given interval.</summary>
    private sealed class LongAgoHost(string interval) : FoundryHost
    {
        private readonly InMemoryProposalStore store = new(new Aged());

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("foundry:proposals:purge-interval", interval);
            builder.ConfigureTestServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IProposalRepository>(store));
                services.Replace(ServiceDescriptor.Singleton<IKeptProposalsGateway>(store));
            });
        }
    }

    private sealed class Aged : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => base.GetUtcNow().AddDays(-365);
    }
}
