using Foundry.Domain.SharedKernel;
using Foundry.Api.Catalogue;
using Foundry.Infrastructure.Catalogue;
using Foundry.IntegrationTest.ProposalPurge;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.Catalogue;

/// <summary>The projection of the catalogue as a hosted service (EP-001-S01, FR-101): a pass at start, then one at each interval.</summary>
public sealed class CatalogueProjectionTest : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly SteppedTime time = new();
    private readonly CollectedLogger<CatalogueProjection> logger = new();
    private readonly SemaphoreSlim passes = new(0);
    private int passCount;
    private Action whatThePassDoes = () => { };

    public void Dispose() => passes.Dispose();

    private CatalogueProjection Projection(TimeSpan interval) => new((_, _) =>
    {
        Interlocked.Increment(ref passCount);
        try
        {
            whatThePassDoes();
        }
        finally
        {
            passes.Release();
        }

        return Task.CompletedTask;
    }, interval, time, logger);

    [Fact]
    public async Task Runs_a_pass_at_start_then_one_at_each_interval()
    {
        using var projection = Projection(Interval);

        await projection.StartAsync(TestContext.Current.CancellationToken);
        Assert.True(await passes.WaitAsync(Patience, TestContext.Current.CancellationToken));
        await WaitingOnItsTimer();
        time.Advance(Interval - TimeSpan.FromSeconds(1));
        Assert.Equal(1, passCount);
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(await passes.WaitAsync(Patience, TestContext.Current.CancellationToken));

        Assert.Equal(2, passCount);
        await projection.StopAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task Projects_nothing_when_the_interval_is_zero_or_negative(int minutes)
    {
        using var projection = Projection(TimeSpan.FromMinutes(minutes));

        await projection.StartAsync(TestContext.Current.CancellationToken);
        await projection.ExecuteTask!.WaitAsync(Patience, TestContext.Current.CancellationToken);
        time.Advance(TimeSpan.FromDays(1));

        Assert.Equal((0, 0), (passCount, time.TimersCreated));
    }

    [Fact]
    public async Task A_failing_pass_is_logged_and_the_next_one_comes()
    {
        whatThePassDoes = () => throw new InvalidOperationException("Microcks does not answer");
        using var projection = Projection(Interval);

        await projection.StartAsync(TestContext.Current.CancellationToken);
        Assert.True(await passes.WaitAsync(Patience, TestContext.Current.CancellationToken));
        await WaitingOnItsTimer();
        whatThePassDoes = () => { };
        time.Advance(Interval);
        Assert.True(await passes.WaitAsync(Patience, TestContext.Current.CancellationToken));

        Assert.Equal(2, passCount);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("InvalidOperationException: Microcks does not answer", entry.Message, StringComparison.Ordinal);
        Assert.False(projection.ExecuteTask!.IsCompleted);
        await projection.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Each_step_of_a_pass_runs_after_a_failing_one_and_every_failure_is_logged()
    {
        var ran = new List<string>();
        using var projection = new CatalogueProjection(CatalogueModule.StepsOf(
            (_, _) => { ran.Add("catalogue"); throw new InvalidOperationException("Microcks does not answer"); },
            (_, _) => { ran.Add("counts"); throw new IOException("The traffic counts cannot be read"); },
            (_, _) =>
            {
                ran.Add("examples");
                return Task.CompletedTask;
            }), Interval, time, logger);

        await projection.ProjectAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["catalogue", "counts", "examples"], ran);
        Assert.Collection(logger.Entries,
            entry => Assert.Contains("InvalidOperationException: Microcks does not answer", entry.Message, StringComparison.Ordinal),
            entry => Assert.Contains("IOException: The traffic counts cannot be read", entry.Message, StringComparison.Ordinal));
        Assert.All(logger.Entries, entry => Assert.Equal(LogLevel.Warning, entry.Level));
    }

    [Fact]
    public async Task A_pass_whose_steps_all_succeed_logs_nothing()
    {
        var ran = 0;
        Task Counted(PassId pass, CancellationToken stopping)
        {
            ran++;
            return Task.CompletedTask;
        }

        using var projection = new CatalogueProjection(CatalogueModule.StepsOf(Counted, Counted), Interval, time, logger);

        await projection.ProjectAsync(TestContext.Current.CancellationToken);

        Assert.Equal((2, 0), (ran, logger.Entries.Count));
    }

    [Fact]
    public async Task A_stop_of_the_host_during_a_pass_is_no_failure_of_the_pass()
    {
        using var stopping = new CancellationTokenSource();
        await stopping.CancelAsync();
        using var projection = new CatalogueProjection(CatalogueModule.StepsOf((_, token) =>
        {
            token.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }), Interval, time, logger);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => projection.ProjectAsync(stopping.Token));

        Assert.Empty(logger.Entries);
    }

    private async Task WaitingOnItsTimer()
    {
        var deadline = DateTime.UtcNow + Patience;
        while (time.TimersCreated == 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }
}
