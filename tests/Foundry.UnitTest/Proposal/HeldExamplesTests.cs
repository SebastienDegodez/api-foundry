using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What the merge into the API's examples file decides beyond the scenarios of examples-merge.feature (#624): the files of
/// another API or version are not the API's (Q3), a name held twice is one existing example, the first file that names a
/// proposed example is the one the report gives, and the added and skipped examples are told per operation.
/// </summary>
public sealed class HeldExamplesTests
{
    private static readonly ApiIdentity Accounts = ApiIdentity.Of("Customer accounts", "1.0.0");
    private static readonly OperationKey BySiren = new("GET /customers/by-siren/{siren}");
    private static readonly OperationKey Open = new("GET /customers/{customerId}/open-items");

    [Theory]
    [InlineData("Customer accounts", "2.0.0")]
    [InlineData("Claims and contracts", "1.0.0")]
    public void A_file_of_another_api_or_version_holds_nothing_for_this_one(string name, string version)
    {
        var held = HeldExamples.Of(Accounts, [File(ApiIdentity.Of(name, version), "examples.yaml", (BySiren, "nominal"))]);

        Assert.Empty(held.NamesOf(BySiren));
        Assert.Equal([new NamedExample(BySiren, "nominal")], held.Merge(Proposal((BySiren, "nominal"))).Added);
    }

    [Fact]
    public void A_name_two_files_hold_is_one_existing_example_and_the_first_file_holds_it()
    {
        var held = HeldExamples.Of(Accounts, [
            File(Accounts, "accounts.examples.yaml", (BySiren, "nominal"), (BySiren, "siren-1")),
            File(Accounts, "examples.yaml", (BySiren, "nominal"))]);

        var merge = held.Merge(Proposal((BySiren, "nominal")));

        Assert.Equal(["nominal", "siren-1"], held.NamesOf(BySiren));
        Assert.Equal([new HeldExample(new NamedExample(BySiren, "nominal"), "accounts.examples.yaml")], merge.Skipped);
        Assert.True(merge.AddsNothing());
    }

    [Fact]
    public void The_added_and_skipped_examples_are_told_per_operation()
    {
        var held = HeldExamples.Of(Accounts, [File(Accounts, "examples.yaml", (BySiren, "nominal"), (Open, "nominal"))]);

        var merge = held.Merge(Proposal((BySiren, "nominal"), (BySiren, "declared-error-404"), (Open, "nominal"), (Open, "declared-error-400")));

        Assert.False(merge.AddsNothing());
        Assert.Equal(["declared-error-404"], merge.AddedTo(BySiren));
        Assert.Equal(["declared-error-400"], merge.AddedTo(Open));
        Assert.Equal([new HeldExample(new NamedExample(Open, "nominal"), "examples.yaml")], merge.SkippedOf(Open));
        Assert.Equal(["nominal"], held.NamesOf(Open));
    }

    // A person's example of GraphQL without its query reads as one of a query: the file still names the field once.
    [Fact]
    public void An_example_of_a_query_holds_the_place_of_the_one_of_the_mutation_of_the_same_field()
    {
        var (query, mutation) = (new OperationKey("QUERY rate"), new OperationKey("MUTATION rate"));
        var held = HeldExamples.Of(Accounts, [File(Accounts, "examples.yaml", (query, "nominal"))]);

        var merge = held.Merge(Proposal((mutation, "nominal"), (mutation, "other"), (new("MUTATION add"), "nominal")));

        Assert.Equal(["nominal"], held.NamesOf(mutation));
        Assert.Empty(held.NamesOf(new OperationKey("MUTATION add")));
        Assert.Equal([new HeldExample(new NamedExample(mutation, "nominal"), "examples.yaml")], merge.SkippedOf(mutation));
        Assert.Empty(merge.SkippedOf(query));
        Assert.Equal(["other"], merge.AddedTo(mutation));
        Assert.Equal(["nominal"], merge.AddedTo(new OperationKey("MUTATION add")));
    }

    [Fact]
    public void An_example_of_a_grpc_method_is_told_under_the_method_though_the_file_reads_as_a_query()
    {
        var (read, method) = (new OperationKey("QUERY Create"), new OperationKey("Create"));
        var held = HeldExamples.Of(Accounts, [File(Accounts, "examples.yaml", (read, "nominal"))]);

        var merge = held.Merge(Proposal((read, "nominal"), (read, "other")));

        Assert.Equal(["other"], merge.AddedTo(method));
        Assert.Equal("nominal", Assert.Single(merge.SkippedOf(method)).Example.Name);
    }

    private static HeldExamples Proposal(params (OperationKey Operation, string Name)[] examples) =>
        HeldExamples.Of(Accounts, [File(Accounts, "proposal.examples.yaml", examples)]);

    private static NamedExamplesFile File(ApiIdentity api, string path, params (OperationKey Operation, string Name)[] examples) =>
        new(api, [.. examples.Select(example => new HeldExample(new NamedExample(example.Operation, example.Name), path))]);
}
