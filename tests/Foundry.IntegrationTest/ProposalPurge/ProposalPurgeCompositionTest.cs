using Foundry.Api.Proposals;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Proposal;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Foundry.IntegrationTest.ProposalPurge;

/// <summary>The interval of the purge as Foundry durations are written, and the wiring checked when the host starts.</summary>
public sealed class ProposalPurgeCompositionTest
{
    private static IConfiguration Settings(string? interval) => new ConfigurationBuilder()
        .AddInMemoryCollection(interval is null ? [] : [new("foundry:proposals:purge-interval", interval)]).Build();

    [Theory]
    [InlineData(null, 600)]
    [InlineData("600", 600)]
    [InlineData("10m", 600)]
    [InlineData("pt10m", 600)]
    [InlineData("PT10M", 600)]
    [InlineData("1d", 86400)]
    [InlineData("500ms", 0.5)]
    [InlineData("0", 0)]
    [InlineData("PT0S", 0)]
    [InlineData("-5m", -300)]
    public void Reads_the_interval_as_a_Foundry_duration(string? text, double seconds) =>
        Assert.Equal(TimeSpan.FromSeconds(seconds), ProposalPurgeComposition.IntervalOf(Settings(text)));

    [Theory]
    [InlineData("0.5ms")]
    [InlineData("1000d")]
    [InlineData("often")]
    public void Refuses_a_value_out_of_range_or_no_duration_at_start(string text)
    {
        var refused = Assert.Throws<InvalidOperationException>(() => ProposalPurgeComposition.IntervalOf(Settings(text)));

        Assert.Contains("foundry.proposals.purge-interval", refused.Message);
    }

    [Fact]
    public void A_missing_proposal_store_fails_at_start_not_at_the_first_round()
    {
        using var provider = Container("10m", store: false, settings: true);

        Assert.Throws<InvalidOperationException>(() => provider.GetServices<IHostedService>().ToList());
    }

    [Fact]
    public void A_missing_settings_gateway_fails_at_start_not_at_the_first_round()
    {
        using var provider = Container("10m", store: true, settings: false);

        Assert.Throws<InvalidOperationException>(() => provider.GetServices<IHostedService>().ToList());
    }

    [Fact]
    public void A_switched_off_purge_needs_no_wiring()
    {
        using var provider = Container("0", store: false, settings: false);

        Assert.Single(provider.GetServices<IHostedService>());
    }

    private static ServiceProvider Container(string interval, bool store, bool settings)
    {
        var services = new ServiceCollection().AddLogging().AddFoundryProposalPurge(Settings(interval));
        if (store)
        {
            services.AddSingleton<IProposalRepository>(new InMemoryProposalStore());
        }

        if (settings)
        {
            services.AddSingleton<ITeamTrafficSettingsGateway>(new NoSettings());
        }

        return services.BuildServiceProvider();
    }

    private sealed class NoSettings : ITeamTrafficSettingsGateway
    {
        public ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(SettingsOf(teamSpaceId));

        public ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReceptionOf(teamSpaceId));

        public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => throw new NotSupportedException();

        public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => throw new NotSupportedException();
    }
}
