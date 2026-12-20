using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.VersionReplay;

/// <summary>
/// The rules of the traffic samples of a replay (EP-003-S04, FR-302) the scenarios do not walk through: at most five
/// samples, the classes of the most calls first and ties by their content, never by the order the log kept them in (Q3);
/// the calls represented never below those of the samples (Q2); a selection taken again with the same samples keeping its
/// date; and a sample holding a masked value found in any JSON string.
/// </summary>
public sealed class ReplayTrafficSamplesTests
{
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly DateTimeOffset At = new(2026, 12, 10, 9, 15, 0, TimeSpan.Zero);

    [Fact]
    public void At_most_five_classes_are_kept_the_most_called_first_and_ties_by_their_content()
    {
        Assert.Equal([1, 4, 2, 5, 0], TrafficSampleCap.Chosen([100, 300, 250, 10, 250, 100], ["f", "a", "d", "x", "b", "c"]));
    }

    [Fact]
    public void Fewer_classes_than_the_cap_are_all_kept()
    {
        Assert.Equal([1, 0], TrafficSampleCap.Chosen([3, 7], ["a", "b"]));
        Assert.Empty(TrafficSampleCap.Chosen([], []));
    }

    [Fact]
    public void The_samples_written_do_not_depend_on_the_order_the_log_kept_their_classes_in()
    {
        TrafficSample[] classes = [Sample("{\"reason\":\"fraudulent\"}", 250), Sample("{\"reason\":\"duplicate\"}", 250), Sample("{\"reason\":\"other\"}", 400)];

        var written = Written(classes);

        Assert.Equal(written, Written([.. classes.Reverse()]));
        Assert.Equal(["{\"reason\":\"other\"}", "{\"reason\":\"duplicate\"}", "{\"reason\":\"fraudulent\"}"], written.Select(sample => sample.Body));
        Assert.Equal(["trafic-1-400-appels", "trafic-2-250-appels", "trafic-3-250-appels"], written.Select(sample => sample.Name));
    }

    [Fact]
    public void The_samples_of_an_operation_are_named_in_their_order_and_represent_the_calls_counted()
    {
        var sampled = SampledOperation.Of(Refunds, [400, 300], 1240);

        Assert.Equal(["trafic-1-400-appels", "trafic-2-300-appels"], sampled.Sampled.Names);
        Assert.Equal(1240, sampled.Sampled.Calls);
        Assert.Equal([new ExampleOfOperation(Refunds, "trafic-1-400-appels"), new ExampleOfOperation(Refunds, "trafic-2-300-appels")], sampled.Examples());
        Assert.False(sampled.IsUnobserved());
    }

    [Fact]
    public void Counts_behind_the_samples_represent_at_least_the_calls_of_the_classes_sampled()
    {
        Assert.Equal(700, SampledOperation.Of(Refunds, [400, 300], 12).Sampled.Calls);
    }

    [Fact]
    public void Calls_beyond_what_a_count_holds_are_refused_rather_than_wrapped()
    {
        Assert.Throws<OverflowException>(() => SampledOperation.Of(Refunds, [int.MaxValue, 1], 0));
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
        Assert.True(selection.AllAmong([verified, new ExampleOfOperation(Refunds, "trafic-1-400-appels")]));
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

    private static TrafficSample Sample(string body, long calls) => new(
        new ReplayableExample("POST /refunds", "traffic-1", new Foundry.Application.Catalogue.ReplayedRequest([], [], body), new Foundry.Application.Catalogue.ReplayedResponse("201", "application/json", [], "{}")),
        calls,
        "traffic.dedup v1");

    private static List<(string Name, string Body)> Written(IReadOnlyList<TrafficSample> classes) =>
        [.. new ReplayedExamples([], 0).Sampling([Refunds], new ReplayTraffic([], classes), At).Samples
            .Select(sample => (sample.Example.Example, sample.Example.Request.Body))];

    private static ReplaySelection Selection(DateTimeOffset at, IReadOnlyList<long> chosen) =>
        new(new VerifiedSelection([], 0), new SampledTraffic(at, [SampledOperation.Of(Refunds, chosen, 1240)]));
}
