using System.Globalization;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The window the traffic kept covers (E2.10, E2.18): never longer than what was observed, so that « not observed for 7
/// days » is never claimed after a restart or on a team space's first day. The comparison with Team context's
/// <c>RetentionDays</c> comes with that class.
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
}
