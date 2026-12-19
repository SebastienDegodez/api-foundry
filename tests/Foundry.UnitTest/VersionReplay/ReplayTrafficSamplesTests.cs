using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.VersionReplay;

/// <summary>
/// The rules of the traffic samples of a replay (EP-003-S04, FR-302) the scenarios do not walk through: at most five samples,
/// the classes of the most calls first and ties in their order of appearance (Q3), the calls represented never below those of
/// the samples (Q2), a selection taken again with the same samples keeping its date, and a sample holding a masked value
/// found in any JSON string.
/// </summary>
public sealed class ReplayTrafficSamplesTests
{
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly DateTimeOffset At = new(2026, 12, 10, 9, 15, 0, TimeSpan.Zero);

    [Fact]
    public void At_most_five_classes_are_kept_the_most_called_first_and_ties_in_their_order_of_appearance()
    {
        Assert.Equal([1, 2, 4, 0, 5], TrafficSampleCap.Chosen([100, 300, 250, 10, 250, 100]));
    }

    [Fact]
    public void Fewer_classes_than_the_cap_are_all_kept()
    {
        Assert.Equal([1, 0], TrafficSampleCap.Chosen([3, 7]));
        Assert.Empty(TrafficSampleCap.Chosen([]));
    }

    [Fact]
    public void The_samples_of_an_operation_are_named_in_their_order_and_represent_the_calls_counted()
    {
        var sampled = SampledOperation.Of(Refunds, [400, 300], 1240);

        Assert.Equal(["traffic-sample-1", "traffic-sample-2"], sampled.Sampled.Names);
        Assert.Equal(1240, sampled.Sampled.Calls);
        Assert.Equal([new ExampleOfOperation(Refunds, "traffic-sample-1"), new ExampleOfOperation(Refunds, "traffic-sample-2")], sampled.Examples());
        Assert.False(sampled.IsUnobserved());
    }

    [Fact]
    public void Counts_behind_the_samples_represent_at_least_the_calls_of_the_classes_sampled()
    {
        Assert.Equal(700, SampledOperation.Of(Refunds, [400, 300], 12).Sampled.Calls);
    }

    [Fact]
    public void An_operation_without_any_call_is_unobserved_and_has_no_sample()
    {
        var sampled = SampledOperation.Of(Refunds, [], 0);

        Assert.True(sampled.IsUnobserved());
        Assert.Empty(sampled.Examples());
    }

    [Fact]
    public void The_samples_of_an_operation_not_sampled_are_none()
    {
        var traffic = new SampledTraffic(At, [SampledOperation.Of(Refunds, [1], 1)]);

        Assert.NotNull(traffic.Of(Refunds));
        Assert.Null(traffic.Of(new OperationKey("GET /refunds/{id}")));
        Assert.Null(SampledTraffic.None.SampledAt);
        Assert.Empty(SampledTraffic.None.Examples());
    }

    [Fact]
    public void A_selection_taken_again_with_the_same_samples_keeps_the_date_of_the_one_kept()
    {
        var kept = Selection(At, [400]);

        Assert.Equal(At, Selection(At.AddHours(1), [400]).DatedAsFor(kept).Traffic.SampledAt);
        Assert.Equal(At.AddHours(1), Selection(At.AddHours(1), [400, 300]).DatedAsFor(kept).Traffic.SampledAt);
    }

    [Fact]
    public void A_selection_is_available_on_the_mock_once_its_samples_are_too()
    {
        var verified = new ExampleOfOperation(Refunds, "remboursement-01");
        var selection = Selection(At, [400]) with { Verified = new VerifiedSelection([verified], 0) };

        Assert.False(selection.AllAmong([verified]));
        Assert.True(selection.AllAmong([verified, new ExampleOfOperation(Refunds, "traffic-sample-1")]));
    }

    [Theory]
    [InlineData("""{"iban":"****","amount":2500}""", true)]
    [InlineData("""{"note":"[REDACTED]"}""", true)]
    [InlineData("""{"iban":"FR7630006000011234567890189","amount":2500}""", false)]
    [InlineData("""{"quote":"say \"hi\"","n":"****1"}""", false)]
    public void A_masked_value_is_found_in_any_string_of_a_json_text(string json, bool masked)
    {
        Assert.Equal(masked, MaskedText.AnyIn(json));
    }

    private static ReplaySelection Selection(DateTimeOffset at, IReadOnlyList<long> chosen) =>
        new(new VerifiedSelection([], 0), new SampledTraffic(at, [SampledOperation.Of(Refunds, chosen, 1240)]));
}
