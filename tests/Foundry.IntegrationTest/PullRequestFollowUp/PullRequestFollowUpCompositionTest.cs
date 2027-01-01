using Foundry.Api.Proposals;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Foundry.IntegrationTest.PullRequestFollowUp;

/// <summary>The interval of the follow-up of the opened pull requests, and the wiring checked when the host starts.</summary>
public sealed class PullRequestFollowUpCompositionTest
{
    private static IConfiguration Settings(string? interval) => new ConfigurationBuilder()
        .AddInMemoryCollection(interval is null ? [] : [new("foundry:proposals:follow-up-interval", interval)]).Build();

    [Theory]
    [InlineData(null, 600)]
    [InlineData("PT10M", 600)]
    [InlineData("30s", 30)]
    [InlineData("PT0S", 0)]
    [InlineData("-5m", -300)]
    public void Reads_the_interval_as_a_Foundry_duration(string? text, double seconds) =>
        Assert.Equal(TimeSpan.FromSeconds(seconds), ProposalPurgeComposition.IntervalOf(Settings(text), PullRequestFollowUpComposition.Setting));

    [Theory]
    [InlineData("0.5ms")]
    [InlineData("often")]
    public void Refuses_a_value_out_of_range_or_no_duration_at_start_naming_its_setting(string text)
    {
        // Refused as the services are composed, before any of them starts.
        var refused = Assert.Throws<InvalidOperationException>(() => Container(text, journal: true, forge: true));

        Assert.Contains("foundry.proposals.follow-up-interval", refused.Message);
    }

    [Fact]
    public void A_missing_journal_fails_at_start_not_at_the_first_round()
    {
        using var provider = Container("10m", journal: false, forge: true);

        Assert.Throws<InvalidOperationException>(() => provider.GetServices<IHostedService>().ToList());
    }

    [Fact]
    public void A_missing_forge_fails_at_start_not_at_the_first_round()
    {
        using var provider = Container("10m", journal: true, forge: false);

        Assert.Throws<InvalidOperationException>(() => provider.GetServices<IHostedService>().ToList());
    }

    [Fact]
    public void A_switched_off_follow_up_needs_no_wiring()
    {
        using var provider = Container("0", journal: false, forge: false);

        Assert.Single(provider.GetServices<IHostedService>());
    }

    private static ServiceProvider Container(string interval, bool journal, bool forge)
    {
        var services = new ServiceCollection().AddLogging().AddFoundryPullRequestFollowUp(Settings(interval));
        services.AddSingleton<IDecisionClock>(new Clock());
        services.AddSingleton<IArchivedSpaces>(new NoneArchived());
        if (journal)
        {
            services.AddSingleton<IDeliveredExamplesJournalGateway>(new NoJournal());
        }

        if (forge)
        {
            services.AddSingleton<IPullRequestMergesGateway>(new NoForge());
        }

        return services.BuildServiceProvider();
    }

    private sealed class NoneArchived : IArchivedSpaces
    {
        public Task<ArchivedSpaces> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(ArchivedSpaces.None);
    }

    private sealed class Clock : IDecisionClock
    {
        public DateTimeOffset Now() => DateTimeOffset.UnixEpoch;
    }

    private sealed class NoJournal : IDeliveredExamplesJournalGateway
    {
        public ExampleDeliveries Journal(TeamSpaceId teamSpaceId) => throw new NotSupportedException();

        public IReadOnlyList<TeamSpaceId> TeamSpaces() => throw new NotSupportedException();

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class NoForge : IPullRequestMergesGateway
    {
        public ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException("It is never asked to close.");

        public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromException<ForgePullRequestStatus>(new NotSupportedException());

        public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromException<ForgeMergeResult>(new NotSupportedException());
    }
}
