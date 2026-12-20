using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The fields the version in force added to the request of an operation, as the page of the operation shows them
/// (EP-001-S23, FR-301), in the cases no scenario reaches: only a field (a property or a parameter) added to the request,
/// never one removed, one added to a response, a value added to an enumeration or a change of the operation itself; only
/// the merged comparison that delivered the version in force, never one still proposed nor one of another version; the
/// place before the name, the segments of a nested name joined by a dot, the items of an array named <c>[]</c> after it.
/// </summary>
public sealed class AddedFieldsTest
{
    private const string RefundsCreate = "POST /refunds";
    private static readonly ApiIdentity InForce = ApiIdentity.Of("acme-payments", "3.0.0");

    [Fact]
    public void A_property_and_a_parameter_added_to_the_request_are_the_fields_added_each_by_its_place_and_its_name()
    {
        var added = AddedFieldsViewModel.Of(Kept(Merged("3.0.0", Change("request", ["body", "metadata", "source"]), Change("request", ["query", "dryRun"], kind: "parameter"), Change("request", ["body", "lines", "[]", "sku"]))), InForce, RefundsCreate);

        var shown = Assert.IsType<AddedFieldsViewModel>(added);
        Assert.Equal("3.0.0", shown.Version);
        Assert.Equal([new AddedFieldViewModel("body", "metadata.source"), new AddedFieldViewModel("query", "dryRun"), new AddedFieldViewModel("body", "lines[].sku")], shown.Fields);
    }

    [Theory]
    [InlineData("201", "property", "added")]
    [InlineData("request", "property", "removed")]
    [InlineData("request", "enum-value", "added")]
    public void A_change_other_than_a_field_added_to_the_request_adds_no_field(string part, string kind, string sign) =>
        Assert.Null(AddedFieldsViewModel.Of(Kept(Merged("3.0.0", Change(part, ["body", "status"], kind, sign))), InForce, RefundsCreate));

    [Fact]
    public void A_change_of_the_operation_itself_adds_no_field() =>
        Assert.Null(AddedFieldsViewModel.Of(Kept(Merged("3.0.0", Change("request", ["body"]))), InForce, RefundsCreate));

    [Fact]
    public void A_field_added_to_another_operation_is_not_one_of_this_operation() =>
        Assert.Null(AddedFieldsViewModel.Of(Kept(Merged("3.0.0", Change("request", ["body", "metadata"]))), InForce, "GET /refunds/{refundId}"));

    [Fact]
    public void A_comparison_still_proposed_adds_no_field_to_the_version_in_force() =>
        Assert.Null(AddedFieldsViewModel.Of(Kept(Comparison("3.0.0", null, Change("request", ["body", "metadata"]))), InForce, RefundsCreate));

    [Fact]
    public void A_merged_comparison_of_another_version_adds_no_field_to_the_version_in_force() =>
        Assert.Null(AddedFieldsViewModel.Of(Kept(Merged("3.1.0", Change("request", ["body", "metadata"]))), InForce, RefundsCreate));

    [Fact]
    public void A_merged_comparison_of_another_api_adds_no_field() =>
        Assert.Null(AddedFieldsViewModel.Of(Kept(Merged("3.0.0", Change("request", ["body", "metadata"]))), ApiIdentity.Of("geo-referential", "3.0.0"), RefundsCreate));

    private static VersionComparisons Kept(VersionComparison comparison) => VersionComparisons.Of([comparison]);

    private static VersionComparison Merged(string proposed, params OperationChange[] changes) =>
        Comparison(proposed, new DateTimeOffset(2026, 12, 10, 14, 5, 0, TimeSpan.Zero), changes);

    private static VersionComparison Comparison(string proposed, DateTimeOffset? mergedAt, params OperationChange[] changes) => new(
        new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(
                new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion(proposed)),
                new ComparisonPrint(new OperationsPrint("in-force"), new OperationsPrint("proposed"))),
            new ComparisonFindings(
                new ComparisonState(new DateTimeOffset(2026, 12, 9, 9, 50, 0, TimeSpan.Zero), mergedAt),
                ChangedOperations.Of([new ChangedOperation(new OperationName(new OperationKey(RefundsCreate), new OperationId("refunds.create")), new OperationChanges(changes))]))));

    private static OperationChange Change(string part, string[] location, string kind = "property", string sign = "added") => new(
        new ChangeSite(new ChangePlace(new MessagePart(part), [.. location]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(string.Empty))),
        new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict("compatible")));
}
