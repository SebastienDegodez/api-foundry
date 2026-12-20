using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// The divergences Test design counts of each API for the catalogue (EP-001-S10, FR-102, E2.6), at the use-case level:
/// over the replicas and team spaces that counted an API, each divergence counts once, its last hour of counts is the
/// latest of them, and a divergence is accepted once a team space that counted it ignored its rule for the API; each divergence not accepted
/// carries the first hour of the window that counted it (EP-001-S21). The
/// counts are the in-memory shared volume, the decisions the in-memory journal; the scenarios of the catalogue cover the
/// card itself (catalogue-traffic-divergences.feature).
/// </summary>
public sealed class CountApiDivergencesTest
{
    private static readonly DateTimeOffset Earlier = new(2026, 12, 9, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Orders = ApiIdentity.Of("acme-orders", "1.2.0");
    private static readonly OperationKey Create = new("POST /orders");
    private static readonly DivergenceKey Amount = Key("amount", DivergenceRule.ValueOutsideBounds);
    private static readonly DivergenceKey Note = Key("note", DivergenceRule.FieldNotDeclared);

    private readonly SharedCountsVolume volume = new();
    private readonly DecidedDivergences journal = new();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Over_the_hours_and_replicas_of_a_team_space_each_divergence_counts_once_and_the_last_hour_is_the_latest(bool laterFirst)
    {
        var hours = laterFirst ? new[] { Later, Earlier } : [Earlier, Later];
        Count("orders-team", "replica-0", (hours[0], [Amount, Note]), (hours[1], [Amount]));
        Count("orders-team", "replica-1", (Earlier, [Note]));

        var counts = await Handle();

        Assert.Equal([(Orders, 1, 1, 0, Later)], counts.Select(Totals));
        Assert.Equal([Seen(Amount, Earlier), Seen(Note, Earlier)], Unaccepted(counts));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Over_team_spaces_each_divergence_counts_once_accepted_once_one_that_counted_it_ignored_its_rule(bool acceptingFirst)
    {
        string[] teams = acceptingFirst ? ["orders-team", "checkout-team"] : ["checkout-team", "orders-team"];
        Count(teams[0], "replica-0", (acceptingFirst ? Later : Earlier, [Amount, Note]));
        Count(teams[1], "replica-0", (acceptingFirst ? Earlier : Later, [Note]));
        Accept("orders-team", Note);

        var counts = await Handle();

        Assert.Equal([(Orders, 1, 1, 1, Later)], counts.Select(Totals));
        Assert.Equal([Seen(Amount, acceptingFirst ? Later : Earlier)], Unaccepted(counts));
    }

    [Fact]
    public async Task A_decision_of_a_team_space_that_counted_the_API_but_not_the_divergence_does_not_accept_it()
    {
        Count("checkout-team", "replica-0", (Later, [Note]));
        Count("orders-team", "replica-0", (Later, []));
        Accept("orders-team", Note);

        var counts = await Handle();

        Assert.Equal([(Orders, 0, 1, 0, Later)], counts.Select(Totals));
        Assert.Equal([Seen(Note, Later)], Unaccepted(counts));
    }

    [Fact]
    public async Task An_hour_that_ended_before_the_window_is_not_counted_and_an_API_counted_only_then_is_not_listed()
    {
        Count("orders-team", "replica-0", (Earlier, [Amount]), (Later, [Note]));
        Count("orders-team", "replica-1", (Earlier, [Amount]));

        var counts = await new ApiDivergenceCountsOfDesign(volume, journal, DivergenceDecisionsBound.Default).CountSinceAsync(Earlier.AddHours(1), TestContext.Current.CancellationToken);

        Assert.Equal([(Orders, 0, 1, 0, Later)], counts.Select(Totals));
        Assert.Equal([Seen(Note, Later)], Unaccepted(counts));
    }

    // EP-001-S24: the same divergences told operation by operation, for the page of the API.
    [Fact]
    public async Task Each_operation_counts_its_own_divergences_breaking_non_breaking_and_accepted()
    {
        Count("orders-team", "replica-0", (Later, [Amount, Note]));
        Accept("orders-team", Note);

        var counted = Assert.Single(await Handle());

        Assert.Equal([(Create, 1, 1, 1)], counted.Operations.Select(operation => (operation.Operation, operation.Breaking, operation.NonBreaking, operation.Accepted)));
    }


    private async Task<IReadOnlyList<PublishedApiDivergenceCount>> Handle() =>
        await new ApiDivergenceCountsOfDesign(volume, journal, DivergenceDecisionsBound.Default).CountSinceAsync(Earlier.AddDays(-7), TestContext.Current.CancellationToken);

    private static (ApiIdentity Api, int Breaking, int NonBreaking, int Accepted, DateTimeOffset LastHour) Totals(PublishedApiDivergenceCount count) =>
        (count.Api, count.Breaking, count.NonBreaking, count.Accepted, count.LastHour);

    /// <summary>The divergences of the only API counted no decision accepted, in the order of their field (EP-001-S21).</summary>
    private static IEnumerable<PublishedSeenDivergence> Unaccepted(IReadOnlyList<PublishedApiDivergenceCount> counts) =>
        Assert.Single(counts).Unaccepted.OrderBy(divergence => divergence.Field, StringComparer.Ordinal);

    private static PublishedSeenDivergence Seen(DivergenceKey divergence, DateTimeOffset firstHour) =>
        new(Create, divergence.Rule.Identifier(), divergence.Place.Part, divergence.Place.Field.Path(), firstHour);

    /// <summary>The counts one replica of the team space kept for acme-orders, in each hour its calls and divergences.</summary>
    private void Count(string team, string replica, params (DateTimeOffset Hour, DivergenceKey[] Divergences)[] hours) =>
        volume.Save(ReplicaTrafficCounts.Recall(new TeamSpaceId(team), new ReplicaId(replica), new CountedReceptions(
            new CountedPeriod(new CountingSince(Earlier), Later.AddMinutes(10)),
            HourlyCounts.Of(hours.Select(hour => KeyValuePair.Create(new ApiHour(Orders, CountedHour.Of(hour.Hour)), ApiTrafficCounts.Of(
            [
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(Create), new CallCount(12)),
                .. hour.Divergences.Select(divergence => KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedDivergence(Create, divergence), new CallCount(3))),
            ])))))));

    /// <summary>A person of the team ignores the rule of that divergence for acme-orders (E2.6).</summary>
    private void Accept(string team, DivergenceKey divergence) => journal.Record(
        new TeamSpaceId(team),
        new DivergenceDecided(
            new DivergenceVerdict(new DivergenceSubject(Orders, new DivergencePoint(Create, divergence)), DivergenceChoice.RuleIgnored),
            new DivergenceStamp(new Decider("ines"), Later)),
        DivergenceDecisionsBound.Standard,
        _ => true);

    private static DivergenceKey Key(string field, DivergenceRule rule) =>
        new(new DivergencePlace("request", new DivergenceField(DivergenceLocation.Body, new FieldPath([field]))), rule);
}
