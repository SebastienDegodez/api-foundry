using System.Globalization;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The window the traffic kept covers (E2.10, E2.18): never longer than what was observed, so that « not observed for 7
/// days » is never claimed after a restart or on a team space's first day. Java: RetentionPeriodTest, but for
/// <c>theReceptionKeepsWhatTheSettingsScreenProposesAndNothingElse</c>, which compares with Team context's
/// <c>RetentionDays</c>, not ported yet: it comes with that class.
/// </summary>
public sealed class RetentionPeriodTest
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-04T09:00:00Z", CultureInfo.InvariantCulture);
    private static readonly RetentionPeriod Week = RetentionPeriod.DefaultPeriod();

    [Fact]
    public void A_team_space_keeps_its_traffic_from_one_to_thirty_days()
    {
        Assert.Equal([1L, 30L], new[] { RetentionPeriod.OfDays(1).Days, RetentionPeriod.OfDays(30).Days });
        var refusal = Assert.Throws<RetentionPeriodInvalidException>(() => RetentionPeriod.OfDays(31));
        Assert.Equal((RetentionPeriodInvalidException.Reason, 31L), (refusal.Message, refusal.Days));
        Assert.Throws<RetentionPeriodInvalidException>(() => RetentionPeriod.OfDays(0));
    }

    [Fact]
    public void The_window_is_the_retention_when_the_traffic_is_complete_since_longer() =>
        Assert.Equal([TimeSpan.FromDays(7), TimeSpan.FromDays(7)],
            new[] { Week.Window(Now, Now - TimeSpan.FromDays(9)), Week.Window(Now, Now - TimeSpan.FromDays(7)) });

    [Fact]
    public void The_window_is_what_was_observed_when_the_traffic_is_complete_only_since_later() =>
        Assert.Equal(TimeSpan.FromHours(50), Week.Window(Now, Now - TimeSpan.FromHours(50)));

    [Fact]
    public void Without_any_traffic_or_with_a_moment_to_come_the_window_is_nothing() =>
        Assert.Equal([TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero],
            new[] { Week.Window(Now, null), Week.Window(Now, Now.AddSeconds(1)), Week.Window(Now, Now) });

    [Fact]
    public void The_first_reception_kept_opens_the_history()
    {
        var none = new Reception(new Exchanges([]), new IgnoredSpans(0));
        var history = new TrafficHistory(
        [
            new ReceivedTraffic(Now, none), new ReceivedTraffic(Now.AddSeconds(-60), none), new ReceivedTraffic(Now.AddSeconds(60), none),
        ]);

        Assert.Equal(Now.AddSeconds(-60), history.FirstReceivedAt());
        Assert.Null(TrafficHistory.Empty().FirstReceivedAt());
    }
}
