using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// Decides for the rules of a migration client-migration.feature does not walk through (FR-505): which operations a lock names,
/// which comparison of the portal answers, and which change a refusal of the compiler is blamed on.
/// </summary>
public sealed class ClientMigrationRulesTests
{
    // As Kiota reads the patterns of a lock.
    [Theory]
    [InlineData("/orders/{orderId}#GET", "GET /orders/{orderId}", true)]
    [InlineData("/orders/{orderId}#GET", "DELETE /orders/{orderId}", false)]
    [InlineData("/orders/{orderId}#get, delete", "DELETE /orders/{orderId}", true)]
    [InlineData("/orders", "POST /orders", true)]
    [InlineData("/orders", "GET /orders/{orderId}", false)]
    [InlineData("/orders", "GET /v2/orders", false)]
    [InlineData("/orders#GET", "/orders", false)]
    [InlineData("/orders", "/orders", true)]
    [InlineData("/orders/*", "GET /orders/{orderId}", true)]
    [InlineData("/orders/*", "GET /orders/{orderId}/lines", false)]
    [InlineData("/orders/**", "GET /orders/{orderId}/lines", true)]
    [InlineData("/**/lines", "GET /orders/{orderId}/lines", true)]
    [InlineData("/**/orders", "POST /orders", true)]
    [InlineData("/order?", "POST /orders", true)]
    [InlineData("/order?", "POST /order/", false)]
    [InlineData("/orders.v2", "POST /orders-v2", false)]
    [InlineData("**", "GET /orders/{orderId}/lines", true)]
    public void A_lock_names_the_operations_its_patterns_cover(string pattern, string operation, bool named)
    {
        var lonely = new OperationFilters([new OperationFilter(pattern)]);

        Assert.Equal(named, new GenerationFilters(lonely, OperationFilters.None).Keep(OperationAddress.Of(operation)));
        Assert.Equal(!named, new GenerationFilters(OperationFilters.None, lonely).Keep(OperationAddress.Of(operation)));
        Assert.False(new GenerationFilters(lonely, lonely).Keep(OperationAddress.Of(operation)));
    }

    [Fact]
    public void Without_a_pattern_every_operation_is_kept() => Assert.True(GenerationFilters.None.Keep(OperationAddress.Of("GET /orders")));

    // A merged comparison answers even when a pull request proposes the same version again; one from another version says nothing.
    [Fact]
    public void The_merged_comparison_of_the_two_versions_answers()
    {
        var changes = new ClassifiedChanges([]);
        var comparisons = new MigrationComparisons([Comparison("2.4.1", ComparisonStanding.Proposed, ClassifiedChanges.None), Comparison("2.4.1", ComparisonStanding.Merged, changes)]);

        Assert.Same(changes, comparisons.Of(Migration("2.4.1")));
        Assert.Throws<MigrationNotComparedException>(() => comparisons.Of(new ClientMigration(ApiIdentity.Of("acme-orders", "2.4.1"), new ApiVersion("3.1.0"))));
        Assert.Throws<MigrationNotComparedException>(() => new MigrationComparisons([Comparison("2.4.1", ComparisonStanding.Merged, changes)]).Of(Migration("2.3.0")));
        Assert.Equal("3.0.0", Assert.Throws<MigrationOnlyProposedException>(() => new MigrationComparisons([Comparison("2.4.1", ComparisonStanding.Proposed, changes)]).Of(Migration("2.3.0"))).Api.Version.Value);
    }

    // The message that names the type and its member decides; else what holds the member, or the type alone; else nothing.
    [Theory]
    [InlineData("'Order' does not contain a definition for 'Id'", "order.Id", "Order.Id")]
    [InlineData("Cannot convert type 'int' to 'string'", "order.Id", "Order.Id", "Receipt.Id")]
    [InlineData("'Address' is obsolete", "Address", "Address.")]
    [InlineData("'Order' does not contain a definition for 'Total'", "order.Total")]
    [InlineData("'Identity' is missing", "Identity")]
    [InlineData("; expected", "")]
    public void A_refusal_is_blamed_on_what_it_names_the_most_surely(string message, string code, params string[] blamed)
    {
        string[] symbols = ["Order.Id", "Receipt.Id", "Address."];
        var traces = new ChangeTraces(symbols.Select(symbol => new ChangeTrace(Change(symbol), new[] { new ClientSymbol(symbol.Split('.')[0], symbol.Split('.')[1]) }.ToValueList())));

        var touched = traces.TouchedBy([Finding(message, code)]);

        Assert.Equal(blamed, touched.Select(change => change.Place.Operation.Name));
    }

    // A field removed from two types: a line about either is about the change.
    [Fact]
    public void A_change_of_several_symbols_is_blamed_when_one_of_them_is_named()
    {
        var change = Change("Order.Id");
        var traces = new ChangeTraces([new ChangeTrace(change, new[] { new ClientSymbol("Receipt", "Id"), new ClientSymbol("Order", "Total") }.ToValueList())]);

        Assert.Equal([change], traces.TouchedBy([Finding("'Order' does not contain a definition for 'Total'", "order.Total")]));
    }

    // Nothing touched is an answer only when everything was read; what was not is told by path.
    [Fact]
    public void Nothing_touched_is_told_only_when_all_was_read()
    {
        UnreadPlace[] places = [UnreadPlace.Whole(new RepositoryPath("lib/b.csproj")), UnreadPlace.Whole(new RepositoryPath("app/a.csproj"))];
        var clean = new CompilerRun(new List<CompilerFinding>().ToValueList(), new List<UnreadPlace>().ToValueList());
        var partial = clean with { Unread = places.ToValueList() };
        var broken = partial with { Findings = new[] { Finding("; expected", string.Empty) }.ToValueList() };

        Assert.Empty(new MigrationCompilation(new CompilerRuns(clean, clean), new ChangeTraces([])).Unread());
        Assert.Throws<ConsumerNotReadException>(() => new MigrationCompilation(new CompilerRuns(clean, partial), new ChangeTraces([])).Unread());
        Assert.Equal([places[1], places[0]], new MigrationCompilation(new CompilerRuns(clean, broken), new ChangeTraces([])).Unread());
    }

    // Only a field the request now needs is marked required in the client compiled.
    [Theory]
    [InlineData("request", "required", "added", "breaking", true)]
    [InlineData("request", "property", "added", "breaking", true)]
    [InlineData("request", "property", "added", "compatible", false)]
    [InlineData("request", "property", "removed", "breaking", false)]
    [InlineData("request", "type", "added", "breaking", false)]
    [InlineData("200", "required", "added", "breaking", false)]
    public void A_field_is_required_when_the_request_now_needs_it(string part, string kind, string sign, string verdict, bool required) =>
        Assert.Equal(required, new ClassifiedChange(new ChangedPlace(new MigratedOperation("o", OperationAddress.Of("POST /o")), new ChangedPart(part, "body/f".Split('/').ToValueList())),
            new ClassifiedFact(new ChangedFact(kind, string.Empty), new ChangeRuling(sign, verdict))).RequiresAField());

    private static CompilerFinding Finding(string message, string code) => new(new SourceLine(new RepositoryPath("a.cs"), 1), new CompilerWords(message, code));

    private static ClientMigration Migration(string from) => new(ApiIdentity.Of("acme-orders", from), new ApiVersion("3.0.0"));

    private static MigrationComparison Comparison(string from, ComparisonStanding standing, ClassifiedChanges changes) => new(Migration(from), new ComparisonReading(standing, changes));

    private static ClassifiedChange Change(string name) => new(new ChangedPlace(new MigratedOperation(name, OperationAddress.Of("GET /x")), new ChangedPart("200", "body".Split('/').ToValueList())),
        new ClassifiedFact(new ChangedFact("property", string.Empty), new ChangeRuling("removed", "breaking")));
}
