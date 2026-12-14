using System.Globalization;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// The traffic counts kept in the directory the replicas share (EP-001-S09, FR-102, FR-103, NFR-02): the counts of each
/// replica in <c>&lt;team space&gt;/traffic-counts/&lt;replica&gt;.json</c> and their sum in
/// <c>&lt;team space&gt;/traffic-counts.json</c>, read back whole; nothing before the first; a document that cannot be read
/// counts as none and is told. Values of the story: payments-team, acme-payments 2.3.0, refunds.create.
/// </summary>
public sealed class FileTrafficCountsTest : IDisposable
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly DateTimeOffset Since = new(2026, 12, 2, 9, 58, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Last = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-traffic-counts-").FullName;
    private readonly List<string> skipped = [];

    [Fact]
    public async Task The_counts_saved_and_removed_asynchronously_are_read_back_the_same_way()
    {
        var token = TestContext.Current.CancellationToken;
        await Replicas().SaveAsync(Counts("replica-1"), token);
        await Replicas().SaveAsync(Counts("replica-2"), token);

        var found = await Replicas().FindAsync(PaymentsTeam, new ReplicaId("replica-1"), token);

        Assert.Equal(Recorded(Counts("replica-1")), Recorded(found!));
        Assert.Equal(2, (await Replicas().AllInAsync(PaymentsTeam, token)).Count);
        Assert.Equal([PaymentsTeam], await Replicas().TeamSpacesAsync(token));

        await Replicas().RemoveAsync(Counts("replica-1"), token);

        Assert.Null(await Replicas().FindAsync(PaymentsTeam, new ReplicaId("replica-1"), token));
        Assert.Equal("replica-2", Recorded(Assert.Single(await Replicas().AllInAsync(PaymentsTeam, token))).Replica);
    }

    [Fact]
    public async Task Before_the_first_counts_there_is_none_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;

        Assert.Null(await Replicas().FindAsync(PaymentsTeam, new ReplicaId("replica-1"), token));
        Assert.Empty(await Replicas().AllInAsync(PaymentsTeam, token));
        Assert.Empty(await Replicas().TeamSpacesAsync(token));
        Assert.Null(await Sums().ReadAsync(PaymentsTeam, token));
    }

    [Fact]
    public async Task A_document_of_counts_that_cannot_be_read_asynchronously_counts_as_none_and_is_told()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", "traffic-counts"));
        File.WriteAllText(Path.Combine(directory, "payments-team", "traffic-counts", "replica-1.json"), "{ not json");

        Assert.Null(await Replicas().FindAsync(PaymentsTeam, new ReplicaId("replica-1"), TestContext.Current.CancellationToken));
        Assert.Empty(await Replicas().AllInAsync(PaymentsTeam, TestContext.Current.CancellationToken));
        Assert.NotEmpty(skipped);
    }

    [Fact]
    public async Task The_sum_written_asynchronously_is_read_back_whole()
    {
        var token = TestContext.Current.CancellationToken;
        var sum = SummedTrafficCounts.Of(
            Last.AddMinutes(30), RetentionPeriod.OfDays(7), Counts("replica-1").AddTo(TrafficSum.None(), Last.AddDays(-7)));

        await Sums().WriteAsync(PaymentsTeam, sum, token);

        Assert.Equal(sum, await Sums().ReadAsync(PaymentsTeam, token));
    }

    [Fact]
    public async Task A_sum_that_cannot_be_read_asynchronously_counts_as_none_and_is_told()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team"));
        File.WriteAllText(Path.Combine(directory, "payments-team", "traffic-counts.json"), "{ not json");

        Assert.Null(await Sums().ReadAsync(PaymentsTeam, TestContext.Current.CancellationToken));
        Assert.Single(skipped);
    }

    [Fact]
    public async Task A_cancelled_listing_of_the_team_spaces_is_not_answered()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await Replicas().TeamSpacesAsync(cancelled.Token));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task The_counts_of_a_replica_are_read_back_whole_from_their_own_file()
    {
        await Replicas().SaveAsync(Counts("replica-1"), TestContext.Current.CancellationToken);

        var found = await Replicas().FindAsync(PaymentsTeam, new ReplicaId("replica-1"), TestContext.Current.CancellationToken);

        Assert.Equal(Recorded(Counts("replica-1")), Recorded(found!));
        Assert.Equal(Recorded(Counts("replica-1")), Recorded(Assert.Single((await Replicas().AllInAsync(PaymentsTeam, TestContext.Current.CancellationToken)))));
        Assert.Equal([PaymentsTeam], await Replicas().TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Equal(["replica-1.json"], Directory.EnumerateFiles(Path.Combine(directory, "payments-team", "traffic-counts")).Select(Path.GetFileName));
    }

    [Fact]
    public async Task The_calls_of_each_caller_are_kept_as_its_name_its_operation_and_its_calls_only()
    {
        await Replicas().SaveAsync(Counts("replica-1"), TestContext.Current.CancellationToken);

        var document = File.ReadAllText(Path.Combine(directory, "payments-team", "traffic-counts", "replica-1.json"));

        Assert.Contains(
            "{\"kind\":\"CALLER\",\"operation\":\"POST /refunds\",\"calls\":2,\"caller\":\"checkout-service\"},"
            + "{\"kind\":\"CALLER\",\"operation\":\"POST /refunds\",\"calls\":1,\"caller\":\"orders-service\"}",
            document,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_counts_of_a_replica_removed_are_no_longer_read()
    {
        await Replicas().SaveAsync(Counts("replica-1"), TestContext.Current.CancellationToken);
        await Replicas().SaveAsync(Counts("replica-2"), TestContext.Current.CancellationToken);

        await Replicas().RemoveAsync(Counts("replica-1"), TestContext.Current.CancellationToken);

        Assert.Equal("replica-2", Recorded(Assert.Single((await Replicas().AllInAsync(PaymentsTeam, TestContext.Current.CancellationToken)))).Replica);
        Assert.Null(await Replicas().FindAsync(PaymentsTeam, new ReplicaId("replica-1"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Before_the_first_counts_there_is_none()
    {
        Assert.Null(await Replicas().FindAsync(PaymentsTeam, new ReplicaId("replica-1"), TestContext.Current.CancellationToken));
        Assert.Empty(await Replicas().AllInAsync(PaymentsTeam, TestContext.Current.CancellationToken));
        Assert.Empty(await Replicas().TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Null(await Sums().ReadAsync(PaymentsTeam, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{\"replica\":\"replica-1\",\"since\":\"2026-12-02T09:58:00Z\",\"last\":\"2026-12-09T10:00:00Z\",\"hours\":[{\"api\":\"acme-payments\",\"version\":\"2.3.0\",\"hour\":\"2026-12-09T10:00:00Z\",\"counts\":[{\"kind\":\"PERHAPS\",\"operation\":\"POST /refunds\",\"calls\":3}]}]}")]
    [InlineData("{\"replica\":\"replica-1\",\"since\":\"2026-12-02T09:58:00Z\",\"last\":\"2026-12-09T10:00:00Z\",\"hours\":[{\"api\":\"acme-payments\",\"version\":\"2.3.0\",\"hour\":\"2026-12-09T10:00:00Z\",\"counts\":[{\"kind\":\"DIVERGENCE\",\"operation\":\"POST /refunds\",\"calls\":3,\"part\":\"request\",\"location\":\"BODY\",\"path\":[\"amount\"],\"rule\":\"PERHAPS\"}]}]}")]
    [InlineData("{\"replica\":\"replica-1\",\"since\":\"2026-12-02T09:58:00Z\",\"last\":\"2026-12-09T10:00:00Z\",\"hours\":[{\"api\":\"acme-payments\",\"version\":\"2.3.0\",\"hour\":\"2026-12-09T10:00:00Z\",\"counts\":[{\"kind\":\"CALLER\",\"operation\":\"POST /refunds\",\"calls\":3}]}]}")]
    [InlineData("{\"replica\":\"replica-1\",\"since\":\"2026-12-02T09:58:00Z\",\"last\":\"2026-12-09T10:00:00Z\",\"hours\":[{\"api\":\"acme-payments\",\"version\":\"2.3.0\",\"hour\":\"2026-12-09T10:00:00Z\",\"counts\":[{\"kind\":\"CALLER\",\"operation\":\"POST /refunds\",\"calls\":3,\"caller\":\" \"}]}]}")]
    [InlineData("{\"replica\":\"../replica-2\",\"since\":\"2026-12-02T09:58:00Z\",\"last\":\"2026-12-09T10:00:00Z\",\"hours\":[]}")]
    public async Task A_document_of_counts_that_cannot_be_read_counts_as_none_and_is_told(string content)
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", "traffic-counts"));
        File.WriteAllText(Path.Combine(directory, "payments-team", "traffic-counts", "replica-1.json"), content);

        Assert.Null(await Replicas().FindAsync(PaymentsTeam, new ReplicaId("replica-1"), TestContext.Current.CancellationToken));
        Assert.Empty(await Replicas().AllInAsync(PaymentsTeam, TestContext.Current.CancellationToken));
        Assert.NotEmpty(skipped);
    }

    [Fact]
    public async Task The_sum_written_by_a_pass_is_read_back_whole()
    {
        var sum = SummedTrafficCounts.Of(
            Last.AddMinutes(30), RetentionPeriod.OfDays(7), Counts("replica-1").AddTo(TrafficSum.None(), Last.AddDays(-7)));

        await Sums().WriteAsync(PaymentsTeam, sum, TestContext.Current.CancellationToken);

        Assert.Equal(sum, await Sums().ReadAsync(PaymentsTeam, TestContext.Current.CancellationToken));
        Assert.True(File.Exists(Path.Combine(directory, "payments-team", "traffic-counts.json")));
    }

    [Fact]
    public async Task A_sum_that_cannot_be_read_counts_as_none_and_is_told()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team"));
        File.WriteAllText(Path.Combine(directory, "payments-team", "traffic-counts.json"), "{ not json");

        Assert.Null(await Sums().ReadAsync(PaymentsTeam, TestContext.Current.CancellationToken));
        Assert.Single(skipped);
    }

    private FileReplicaTrafficCounts Replicas() => new(directory, skipped.Add);

    private FileSummedTrafficCounts Sums() => new(directory, skipped.Add);

    /// <summary>
    /// The counts of the story on 2026-12-09 at 10:00: 3 calls of refunds.create, their amount, one breaking divergence, and
    /// the calls checkout-service and orders-service made (FR-303).
    /// </summary>
    private static ReplicaTrafficCounts Counts(string replica) =>
        ReplicaTrafficCounts.Recall(PaymentsTeam, new ReplicaId(replica), new CountedReceptions(
            new CountedPeriod(new CountingSince(Since), Last),
            HourlyCounts.Of([KeyValuePair.Create(new ApiHour(AcmePayments, CountedHour.Of(Last)), ApiTrafficCounts.Of(
            [
                Count(new CountedOperation(Refunds), 3),
                Count(new CountedField(Refunds, new BodyFieldPlace("request", new FieldPath(["amount"]))), 3),
                Count(new CountedDivergence(Refunds, new DivergenceKey(Amount(), DivergenceRule.ValueOutsideBounds)), 3),
                Count(new CountedCaller(Refunds, new CallerName("orders-service")), 1),
                Count(new CountedCaller(Refunds, new CallerName("checkout-service")), 2),
            ]))])));

    private static DivergencePlace Amount() => new("request", new DivergenceField(DivergenceLocation.Body, new FieldPath(["amount"])));

    private static KeyValuePair<ICountedTraffic, CallCount> Count(ICountedTraffic counted, int calls) => KeyValuePair.Create(counted, new CallCount(calls));

    private static (string Replica, string Counted) Recorded(ReplicaTrafficCounts counts)
    {
        var recording = new Recording();
        counts.RecordTo(recording);
        return (recording.Replica, string.Join(" | ", recording.Lines.Order(StringComparer.Ordinal)));
    }

    /// <summary>What the counts tell of themselves, one line per identity, period and count.</summary>
    private sealed class Recording : IReplicaTrafficCountsRecording
    {
        public string Replica { get; private set; } = string.Empty;

        public List<string> Lines { get; } = [];

        public void Identity(TeamSpaceId teamSpaceId, ReplicaId replica)
        {
            Replica = replica.Value;
            Lines.Add(teamSpaceId.Value);
        }

        public void Period(CountedPeriod period) => Lines.Add(period.ToString());

        public ITrafficCountsRecording Hour(ApiHour hour) => new HourLines(hour, Lines);
    }

    /// <summary>The counts of an hour, one line each.</summary>
    private sealed class HourLines(ApiHour hour, List<string> lines) : ITrafficCountsRecording
    {
        public void Operation(OperationKey operation, CallCount calls) => Add(operation + " calls", calls);

        public void Field(OperationKey operation, BodyFieldPlace field, CallCount calls) => Add(operation + " " + field, calls);

        public void Divergence(OperationKey operation, DivergenceKey divergence, CallCount calls) => Add(operation + " " + divergence, calls);

        public void Caller(OperationKey operation, CallerName caller, CallCount calls) => Add(operation + " called by " + caller.Value, calls);

        private void Add(string counted, CallCount calls) =>
            lines.Add(hour + " " + counted + " " + calls.Value.ToString(CultureInfo.InvariantCulture));
    }
}
