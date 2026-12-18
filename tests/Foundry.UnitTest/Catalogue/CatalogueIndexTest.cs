using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The order and the matches of the index of the search of the catalogue (EP-001-S05, Q1, Q2), in the cases the scenarios
/// meet one at a time or not at all (combinatorial economy): the kinds whatever their names, the names alike but for their
/// operation, their API or their case, a word typed that only starts a word, and a text of no word.
/// </summary>
public sealed class CatalogueIndexTest
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 13, 10, 40, 0, TimeSpan.Zero);

    [Fact]
    public void The_APIs_come_first_then_the_operations_then_the_fields_whatever_their_names()
    {
        var index = CatalogueIndex.Of([
            Api("settlement-refunds"),
            Api("acme-payments", new SearchableOperation("refunds.get", ["refundId"]))]);

        Assert.Equal(
            ["api settlement-refunds", "operation refunds.get of acme-payments", "field refundId in refunds.get of acme-payments"],
            Found(index, "refund"));
    }

    [Fact]
    public void Names_alike_come_in_case_order_then_by_operation_then_by_API()
    {
        var index = CatalogueIndex.Of([
            Api("acme-payments",
                new SearchableOperation("refunds.split", ["RefundId"]),
                new SearchableOperation("refunds.get", ["refundId"]),
                new SearchableOperation("refunds.cancel", ["refundId"])),
            Api("acme-billing", new SearchableOperation("refunds.get", []))]);

        Assert.Equal(
            [
                "operation refunds.cancel of acme-payments", "operation refunds.get of acme-billing", "operation refunds.get of acme-payments",
                "operation refunds.split of acme-payments", "field RefundId in refunds.split of acme-payments",
                "field refundId in refunds.cancel of acme-payments", "field refundId in refunds.get of acme-payments",
            ],
            Found(index, "refund"));
    }

    [Theory]
    [InlineData("refu", 2)]
    [InlineData("pay", 1)]
    [InlineData("zz", 0)]
    [InlineData("a", 1)]
    public void A_word_typed_finds_the_names_one_word_of_which_it_starts(string typed, int found)
    {
        var index = CatalogueIndex.Of([Api("acme-payments", new SearchableOperation("refunds.get", ["refundId"]))]);

        Assert.Equal(found, index.Find(SearchWords.Of(typed)).Total);
    }

    [Fact]
    public void A_text_of_no_word_finds_nothing() =>
        Assert.Same(SearchAnswer.None, CatalogueIndex.Of([Api("acme-payments")]).Find(SearchWords.Of(" - ")));

    /// <summary>EP-002-S03: the teams that own an API find the API, never its operations nor its fields.</summary>
    [Fact]
    public void The_teams_that_own_an_API_find_the_API_alone()
    {
        var index = CatalogueIndex.Of([
            Owned("acme-payments", ["payments-team", "billing-team"], new SearchableOperation("refunds.get", ["teamId"])),
            Api("teams")]);

        Assert.Equal(["api acme-payments"], Found(index, "billing"));
        Assert.Equal(["api acme-payments"], Found(index, "payments-team"));
        Assert.Equal(["api acme-payments", "api teams", "field teamId in refunds.get of acme-payments"], Found(index, "team"));
    }

    /// <summary>EP-002-S03: the group of an operation finds the operation, never its fields; a name found so is no exact match.</summary>
    [Fact]
    public void The_group_of_an_operation_finds_the_operation_after_the_operation_named_exactly()
    {
        var index = CatalogueIndex.Of([
            Api("acme-payments",
                new SearchableOperation(new OperationLabel("refunds.create", "remboursements"), ["amount"]),
                new SearchableOperation(new OperationLabel("remboursements", null), []))]);

        Assert.Equal(["operation remboursements of acme-payments", "operation refunds.create of acme-payments"], Found(index, "remboursements"));
        Assert.Equal(["operation refunds.create of acme-payments"], Found(index, "remboursement refunds"));
    }

    private static SearchableApi Api(string name, params SearchableOperation[] operations) =>
        new(new CatalogueEntry(new ServedApi(ApiIdentity.Of(name, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(Pass))),
            [.. operations]);

    private static SearchableApi Owned(string name, string[] teams, params SearchableOperation[] operations) =>
        new(new CatalogueEntry(
                new ServedApi(ApiIdentity.Of(name, "1.0.0"), ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of(teams.Select(team => new TeamSpaceId(team))), new ImportDate(Pass))),
            [.. operations]);

    private static IEnumerable<string> Found(CatalogueIndex index, string typed) =>
        index.Find(SearchWords.Of(typed)).Shown.Select(Described);

    private static string Described(SearchHit hit) => hit.Spot switch
    {
        { Field: { } field } => $"field {field} in {hit.Spot.Operation} of {hit.Api.Name().Value}",
        { Operation: { } operation } => $"operation {operation} of {hit.Api.Name().Value}",
        _ => $"api {hit.Api.Name().Value}",
    };
}
