using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.ReleaseCalendar;

namespace Foundry.UnitTest.GraphQlChanges;

/// <summary>
/// What a comparison keeps of a GraphQL schema, each operation and each type with those that lead to it, and what a change that keeps its
/// version says of the versions of an API: it proposes none and leaves none.
/// </summary>
public sealed class ElementsOfAComparisonTest
{
    private const string Heading = "# microcksId: films-graph : 1.0.0\n";
    private const string InForce = Heading + "type Query { film: Film shop: Int } type Film { rating: Int title: String }";
    private static readonly ApiName Payments = new("acme-payments");

    [Theory]
    [InlineData("QUERY film", "query", "film")]
    [InlineData("MUTATION addReview", "mutation", "addReview")]
    [InlineData("SUBSCRIPTION reviewAdded", "subscription", "reviewAdded")]
    [InlineData("TYPE Film", "type", "Film")]
    public void The_key_of_an_element_tells_its_kind_and_its_name(string key, string kind, string name)
    {
        Assert.Equal(new SchemaElement(kind, name), SchemaElement.OfGraphQl(new OperationKey(key)));
        var element = SchemaElementViewModel.OfGraphQl(new OperationName(new OperationKey(key), null))!;
        Assert.Equal((kind, name, 0, 0), (element.Kind, element.Name, element.Calls.Count, element.OtherCalls));
    }

    [Theory]
    [InlineData("GET /films")]
    [InlineData("SEND film")]
    public void The_operation_of_another_API_is_no_element_of_a_schema(string key)
    {
        Assert.Null(SchemaElement.OfGraphQl(new OperationKey(key)));
        Assert.Null(SchemaElementViewModel.OfGraphQl(new OperationName(new OperationKey(key), new OperationId("films.list"))));
    }

    [Theory]
    [InlineData(20, 20, 0)]
    [InlineData(23, 20, 3)]
    public void The_first_twenty_operations_that_lead_to_a_type_are_named_and_the_others_counted(int operations, int named, int others)
    {
        var type = SchemaElementViewModel.OfGraphQl(new OperationName(new OperationKey("TYPE Film"), new OperationId("Film") { Others = [.. Enumerable.Range(0, operations).Select(one => $"QUERY q{one}")] }))!;

        Assert.Equal((named, others, "QUERY q0"), (type.Calls.Count, type.OtherCalls, type.Calls[0]));
    }

    [Fact]
    public void A_type_not_compared_is_named_once_whatever_the_sides_it_is_used_on()
    {
        static UncomparedPlace Undeclared(string type, string part) => new(new OperationKey(type), PaymentsProposal.Change(part, "", "undeclared", "", "removed", "").Site);

        var places = UncomparedPlacesViewModel.Of(UncomparedPlaces.Of([Undeclared("TYPE Place", "output"), Undeclared("TYPE Url", "output"), Undeclared("TYPE Place", "input")]));

        Assert.Equal([("Place", "undeclared"), ("Url", "undeclared")], places.Places.Select(place => (Assert.Single(place.Location), place.Kind)));
        Assert.All(places.Places, place => Assert.Null(place.Channel));
    }

    [Fact]
    public async Task A_type_that_changes_is_kept_by_its_name_with_the_operations_that_lead_to_it()
    {
        var kept = await ProposedGraphQlPass.ComparedAsync(InForce, InForce.Replace("rating: Int", string.Empty, StringComparison.Ordinal));

        var name = Assert.Single(Assert.Single(kept.Comparisons).Outcome.Findings.Operations).Name;
        Assert.Equal(("TYPE Film", "Film"), (name.Key.Value, name.Shown()));
        Assert.Equal(["QUERY film"], name.Identifier!.Others);
    }

    // Each of its types is led to by each of its operations: kept, their names would write a catalogue of hundreds of megabytes.
    [Fact]
    public async Task A_schema_whose_types_are_led_to_by_too_many_operations_is_not_classified()
    {
        static string Woven(string field) => Heading + "type Query {" + string.Concat(Enumerable.Range(0, 500).Select(one => $" q{one}{new string('q', 60)}: T0"))
            + " }\n" + string.Concat(Enumerable.Range(0, 500).Select(one => $"type T{one} {{ a: Int {field} next: T{(one + 1) % 500} }}\n"));

        var comparison = Assert.Single((await ProposedGraphQlPass.ComparedAsync(Woven("b: Int"), Woven(string.Empty))).Comparisons);

        Assert.True(comparison.Outcome.Findings.Operations.Unavailable);
        Assert.Empty(comparison.Outcome.Findings.Operations);
    }

    [Theory]
    [InlineData(ChangedOperations.MostNames, 1, false)]
    [InlineData(ChangedOperations.MostNames + 1, 1, true)]
    [InlineData(2, ChangedOperations.MostCharacters / 2, false)]
    [InlineData(2, (ChangedOperations.MostCharacters / 2) + 1, true)]
    public void The_names_kept_of_the_operations_that_lead_to_the_types_are_bounded_all_types_together(int names, int length, bool unavailable)
    {
        var name = new string('x', length);
        NamedOperation[] named =
        [
            new(new OperationKey("TYPE Film"), new OperationId("Film") { Others = [.. Enumerable.Repeat(name, names - (names / 2))] }),
            new(new OperationKey("TYPE Shop"), new OperationId("Shop") { Others = [.. Enumerable.Repeat(name, names / 2)] }),
            new(new OperationKey("QUERY film"), null),
        ];

        Assert.Equal(unavailable, ChangedOperations.ClassifiedBy(new Classification("breaking"), () => [], named).Unavailable);
    }

    [Theory]
    [InlineData("# microcksId: films-graph : 1.0.0\n", 1)]
    [InlineData("# microcksId: other-graph : 1.0.0\n", 0)]
    [InlineData("", 0)]
    public async Task A_schema_proposes_a_version_of_the_API_its_heading_names_alone(string heading, int comparisons) =>
        Assert.Equal(comparisons, (await ProposedGraphQlPass.ComparedAsync(InForce, InForce.Replace(Heading, heading, StringComparison.Ordinal).Replace("rating: Int", string.Empty, StringComparison.Ordinal))).Comparisons.Count());

    [Fact]
    public async Task A_contract_of_another_kind_proposes_no_version_of_a_GraphQL_API() =>
        Assert.Empty((await ProposedGraphQlPass.ComparedAsync(InForce, "openapi: 3.0.3\ninfo: { title: films-graph, version: '2.0.0' }\npaths: {}\n")).Comparisons);

    [Fact]
    public async Task The_version_in_force_stays_so_while_a_pull_request_changes_it_and_no_calendar_opens()
    {
        var kept = await ProposedGraphQlPass.ComparedAsync(InForce, InForce.Replace("rating: Int", string.Empty, StringComparison.Ordinal));

        Assert.False(kept.Comparisons.OnlyPropose(ApiIdentity.Of("films-graph", "1.0.0")));
        Assert.Contains(ApiIdentity.Of("films-graph", "1.0.0"), kept.InForce);
        Assert.Null(kept.LatestComparisonOf(new ApiName("films-graph")));
        Assert.Empty(kept.Comparisons.Latest());
    }

    [Fact]
    public void The_calendar_reads_the_comparison_with_another_version_beside_one_that_keeps_its_own()
    {
        var other = ReleaseCalendarComparisons.Proposing("2.4.1", "3.0.0");
        var comparisons = VersionComparisons.Of([ReleaseCalendarComparisons.Proposing("2.4.1", "2.4.1"), other]);

        Assert.Equal([other], comparisons.Latest());
        Assert.True(comparisons.OnlyPropose(ApiIdentity.Of(Payments.Value, "3.0.0")));
        Assert.False(comparisons.OnlyPropose(ApiIdentity.Of(Payments.Value, "2.4.1")));
    }
}
