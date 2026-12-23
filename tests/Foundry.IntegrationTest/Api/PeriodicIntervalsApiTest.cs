using System.Net;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The intervals of the instance's periodic services, the purge of expired proposals (EP-015), the follow-up of the
/// opened pull requests (FR-104) and the retries of the automatic merges (E4.3), as an operator writes them: zero or negative switches the service off, above zero it is
/// from 1 ms to the longest wait of a timer (4294967294 ms); any other value, or no duration, stops the start of the host.
/// So does the maximum age of an automatic merge, which is above zero.
/// </summary>
public sealed class PeriodicIntervalsApiTest
{
    private const string Purge = "foundry.proposals.purge-interval";
    private const string FollowUp = "foundry.proposals.follow-up-interval";
    private const string MergeRetries = "foundry.automatic-merge.interval";
    private const string MergeAge = "foundry.automatic-merge.max-age";

    [Theory]
    [InlineData(Purge, "PT0S")]
    [InlineData(Purge, "-5m")]
    [InlineData(Purge, "1ms")]
    [InlineData(Purge, "4294967294ms")]
    [InlineData(FollowUp, "PT0S")]
    [InlineData(FollowUp, "-5m")]
    [InlineData(MergeRetries, "PT0S")]
    [InlineData(MergeRetries, "2m")]
    [InlineData(MergeAge, "10675199d")]
    public async Task The_host_starts_with_a_service_off_or_from_one_millisecond_to_the_longest_timer_wait(string setting, string interval)
    {
        using var host = new IntervalHost(setting, interval);
        using var client = host.CreateClient();

        using var response = await client.GetAsync("/q/health/started", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(Purge, "0.5ms")]
    [InlineData(Purge, "4294967295ms")]
    [InlineData(Purge, "often")]
    [InlineData(FollowUp, "0.5ms")]
    [InlineData(MergeRetries, "often")]
    [InlineData(MergeAge, "often")]
    [InlineData(MergeAge, "PT0S")]
    [InlineData(MergeAge, "-1d")]
    public void The_host_does_not_start_on_an_interval_out_of_range_or_no_duration(string setting, string interval)
    {
        using var host = new IntervalHost(setting, interval);

        Assert.Throws<InvalidOperationException>(() => host.CreateClient());
    }

    /// <summary>An Api host with one interval set.</summary>
    private sealed class IntervalHost(string setting, string interval) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string> { [setting] = interval };
    }
}
