using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.MigrationGuides;

/// <summary>
/// The guides <see cref="Foundry.Domain.Catalogue.MigrationGuides"/> proposes beyond the scenarios of the story (FR-304, Q2, Q3): a breaking change no
/// verified example illustrates gets a guide without calls; an operation removed, a call before and none after; a query
/// parameter now required, the call after setting it in the configuration of the request, Kiota's way; an example that is
/// not verified never gives a call; a compatible change gets no guide.
/// </summary>
public sealed class MigrationGuidesTest
{
    private const string ListRefunds = "GET /payments/{paymentId}/refunds";
    private static readonly DateTimeOffset At = new(2026, 12, 9, 9, 50, 0, TimeSpan.Zero);

    [Fact]
    public void A_breaking_change_no_verified_example_illustrates_gets_a_guide_without_calls()
    {
        var guide = Assert.Single(Foundry.Domain.Catalogue.MigrationGuides.ProposedFor(Comparisons(Change("request", ["query", "since"], "required", "added", "breaking")),
            ApiExamples.Of([Example(ReplayOutcome.Failed)]), [Call("since=2026-12-01")]));

        Assert.Null(guide.Calls);
    }

    [Fact]
    public void A_query_parameter_now_required_is_set_in_the_configuration_of_the_call_after()
    {
        var guide = Assert.Single(Foundry.Domain.Catalogue.MigrationGuides.ProposedFor(Comparisons(Change("request", ["query", "since"], "required", "added", "breaking")),
            ApiExamples.Of([Example(ReplayOutcome.Passed)]), [Call("since=2026-12-01")]));

        Assert.Equal("await client.Payments[\"pay-7731\"].Refunds.GetAsync();", guide.Calls?.Code.Before);
        Assert.Equal("await client.Payments[\"pay-7731\"].Refunds.GetAsync(config =>\n{\n    config.QueryParameters.Since = \"2026-12-01\";\n});", guide.Calls?.Code.After);
    }

    [Fact]
    public void An_operation_removed_gets_a_call_before_and_none_after()
    {
        var guide = Assert.Single(Foundry.Domain.Catalogue.MigrationGuides.ProposedFor(Comparisons(Change("operation", [], "operation", "removed", "breaking")),
            ApiExamples.Of([Example(ReplayOutcome.Passed)]), [Call(string.Empty)]));

        Assert.Equal(("refunds de pay-7731", "await client.Payments[\"pay-7731\"].Refunds.GetAsync();", null),
            (guide.Calls?.Example, guide.Calls?.Code.Before, guide.Calls?.Code.After));
    }

    [Fact]
    public void A_compatible_change_gets_no_guide()
    {
        Assert.Empty(Foundry.Domain.Catalogue.MigrationGuides.ProposedFor(Comparisons(Change("request", ["query", "since"], "parameter", "added", "compatible")),
            ApiExamples.Of([Example(ReplayOutcome.Passed)]), [Call(string.Empty)]));
    }

    [Fact]
    public void The_identifier_of_a_guide_is_the_same_for_the_same_change_of_the_same_comparison()
    {
        var change = Change("operation", [], "operation", "removed", "breaking");

        Assert.Equal(Foundry.Domain.Catalogue.MigrationGuides.ProposedFor(Comparisons(change), ApiExamples.None, [])[0].Id,
            Foundry.Domain.Catalogue.MigrationGuides.ProposedFor(Comparisons(change), ApiExamples.None, [])[0].Id);
    }

    private static OperationChange Change(string part, string[] location, string kind, string sign, string verdict) => new(
        new ChangeSite(new ChangePlace(new MessagePart(part), [.. location]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(string.Empty))),
        new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict(verdict)));

    private static DeliveredApiExample Example(ReplayOutcome replay) => new(new ExampleOfOperation(new OperationKey(ListRefunds), "refunds de pay-7731"), new ExampleTrace(
        new ExampleMaking(new ExampleAnswer("nominal", "200"), ["dictionary"]),
        new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", At.AddDays(-2)), At.AddDays(-2)), new ExampleReplay(replay, At.AddDays(-1)))));

    private static ExampleCall Call(string since) => new(new ExampleOfOperation(new OperationKey(ListRefunds), "refunds de pay-7731"), new CallRequest(
        new CallAddress("/payments/pay-7731/refunds", since.Length == 0 ? [] : [new CallMember("since", new CallText(since.Split('=')[1]))]), null));

    private static VersionComparisons Comparisons(OperationChange change) => VersionComparisons.Of([new VersionComparison(
        new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                new ComparisonPrint(new OperationsPrint("sha256:2.4.1"), new OperationsPrint("sha256:3.0.0"))),
            new ComparisonFindings(ComparisonState.ProposedAt(At), ChangedOperations.Of(
            [
                new ChangedOperation(new OperationName(new OperationKey(ListRefunds), new OperationId("refunds.list")), new OperationChanges([change])),
            ]))))]);
}
