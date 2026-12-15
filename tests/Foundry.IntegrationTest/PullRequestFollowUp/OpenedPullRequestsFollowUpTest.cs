using Foundry.Api.Proposals;
using Foundry.IntegrationTest.ProposalPurge;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.PullRequestFollowUp;

/// <summary>The scheduled follow-up of the opened pull requests as a hosted service (FR-104).</summary>
public sealed class OpenedPullRequestsFollowUpTest : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly SteppedTime time = new();
    private readonly CollectedLogger<OpenedPullRequestsFollowUp> logger = new();
    private readonly SemaphoreSlim rounds = new(0);
    private int count;
    private Action failing = () => { };

    public void Dispose() => rounds.Dispose();

    /// <summary>Starts the service and waits until it waits on its timer: the host starts it without waiting for its first line.</summary>
    private async Task<OpenedPullRequestsFollowUp> Started(TimeSpan interval)
    {
        var followUp = FollowUp(interval);
        await followUp.StartAsync(TestContext.Current.CancellationToken);
        var deadline = DateTime.UtcNow + Patience;
        while (time.TimersCreated == 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        return followUp;
    }

    private OpenedPullRequestsFollowUp FollowUp(TimeSpan interval) => new((_, _) =>
    {
        Interlocked.Increment(ref count);
        try
        {
            failing();
        }
        finally
        {
            rounds.Release();
        }

        return Task.CompletedTask;
    }, interval, time, logger);

    [Fact]
    public async Task Runs_a_round_at_each_interval_and_not_before()
    {
        using var followUp = await Started(Interval);

        time.Advance(Interval - TimeSpan.FromSeconds(1));
        Assert.Equal(0, count);
        for (var round = 1; round <= 3; round++)
        {
            time.Advance(round == 1 ? TimeSpan.FromSeconds(1) : Interval);
            Assert.True(await rounds.WaitAsync(Patience, TestContext.Current.CancellationToken));
        }

        Assert.Equal(3, count);
        await followUp.StopAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task Does_nothing_when_the_interval_is_zero_or_negative(int minutes)
    {
        using var followUp = FollowUp(TimeSpan.FromMinutes(minutes));

        await followUp.StartAsync(TestContext.Current.CancellationToken);
        await followUp.ExecuteTask!.WaitAsync(Patience, TestContext.Current.CancellationToken);
        time.Advance(TimeSpan.FromDays(1));

        Assert.Equal((0, 0), (count, time.TimersCreated));
    }

    [Fact]
    public async Task A_failing_round_is_logged_and_the_next_one_comes()
    {
        failing = () => throw new InvalidOperationException("the forge is unreachable");
        using var followUp = await Started(Interval);

        time.Advance(Interval);
        Assert.True(await rounds.WaitAsync(Patience, TestContext.Current.CancellationToken));
        failing = () => { };
        time.Advance(Interval);
        Assert.True(await rounds.WaitAsync(Patience, TestContext.Current.CancellationToken));

        Assert.Equal(2, count);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("InvalidOperationException: the forge is unreachable", entry.Message);
        Assert.False(followUp.ExecuteTask!.IsCompleted);
        await followUp.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Stops_on_cancellation_without_a_last_round()
    {
        using var followUp = await Started(Interval);

        await followUp.StopAsync(TestContext.Current.CancellationToken);
        time.Advance(Interval * 2);

        Assert.True(followUp.ExecuteTask!.IsCompletedSuccessfully);
        Assert.Equal(0, count);
    }
}
