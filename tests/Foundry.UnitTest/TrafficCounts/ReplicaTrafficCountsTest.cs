using System.Globalization;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// The counts of a replica in the sum of the projector (EP-001-S09, FR-102, FR-103), on the branches no scenario reaches:
/// the counts of a replica nothing of which is kept any more go (Q3), and the window is shortened to the start of the
/// oldest replica kept when it counts since less than the retention (Q2). Values of the story: acme-payments 2.3.0,
/// refunds.create, 7 days of retention.
/// </summary>
public sealed class ReplicaTrafficCountsTest
{
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly RetentionPeriod Retention = RetentionPeriod.OfDays(7);

    // Orphan replica file: a replica stopped on 2026-12-02 after 60 calls at 10:15, or with only unbound calls, then removed.
    [Theory]
    [InlineData("2026-12-02T10:00", "2026-12-02T10:15", "2026-12-09T10:58", false)]
    [InlineData("2026-12-02T10:00", "2026-12-02T10:15", "2026-12-09T11:08", true)]
    [InlineData(null, "2026-12-09T10:00", "2026-12-09T10:30", false)]
    public void The_counts_of_a_replica_go_once_neither_an_hour_of_its_counts_nor_its_last_reception_is_kept(
        string? hour, string last, string summedAt, bool expired)
    {
        var replica = Replica("replica-1", At("2026-12-02T09:58"), At(last), hour is null ? [] : [(At(hour), 60)]);

        Assert.Equal(expired, replica.ExpiredAt(Retention.OldestKept(At(summedAt))));
    }

    // Window shortened to the oldest start kept: two replicas started on 2026-12-08 at 10:00 and on 2026-12-09 at 08:00.
    [Theory]
    [InlineData("2026-12-08T10:00", "2026-12-09T08:00", "2026-12-09T10:00", 24)]
    [InlineData("2026-12-02T09:58", "2026-12-09T08:00", "2026-12-09T10:30", 168)]
    public void The_window_is_the_retention_shortened_to_the_start_of_the_oldest_replica_summed(
        string firstStart, string secondStart, string summedAt, long hours)
    {
        var now = At(summedAt);
        var oldestKept = Retention.OldestKept(now);
        var second = Replica("replica-2", At(secondStart), At(secondStart).AddMinutes(30), [(At(secondStart).AddMinutes(30), 3)]);
        var first = Replica("replica-1", At(firstStart), At(firstStart).AddMinutes(30), [(At(firstStart).AddMinutes(30), 60)]);

        var sum = first.AddTo(second.AddTo(TrafficSum.None(), oldestKept), oldestKept);

        Assert.Equal(hours, (long)Retention.Window(now, sum.CountingSince()).TotalHours);
        Assert.Equal(63, Calls(sum));
    }

    private static ReplicaTrafficCounts Replica(string name, DateTimeOffset since, DateTimeOffset last, (DateTimeOffset Hour, int Calls)[] hours) =>
        ReplicaTrafficCounts.Begin(new ReplicaId(name), new CountedReceptions(
            new CountedPeriod(since, last),
            SliceCounts.Of(hours.Select(hour => KeyValuePair.Create(
                new ApiSlice(AcmePayments, CountSlice.Of(hour.Hour)),
                OperationCounts.Of([KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(Refunds), new CallCount(hour.Calls))]))))));

    private static int Calls(TrafficSum sum) =>
        sum.Apis().Single().Value.Entries().Single(entry => entry.Key is CountedOperation).Value.Value;

    private static DateTimeOffset At(string instant) =>
        DateTimeOffset.ParseExact(instant + "Z", "yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
