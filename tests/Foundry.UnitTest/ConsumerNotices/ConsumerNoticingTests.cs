using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ConsumerNotices;

/// <summary>
/// Which teams a proposed version notifies, and of what (#560, FR-303): the operations it breaks only (Q2), the team spaces
/// that declare a calling service (Q1), each told of its own services only; nobody once merged; a notice that names the
/// same operations of the same proposal is not kept again (Q4).
/// </summary>
public sealed class ConsumerNoticingTests
{
    private static readonly DateTimeOffset ProposedAt = new(2026, 12, 9, 11, 5, 0, TimeSpan.Zero);
    private static readonly TeamSpaceId Checkout = new("checkout-team");
    private static readonly TeamSpaceId Billing = new("billing-team");

    private static readonly ServiceTeams Declared = ServiceTeams.Of(
    [
        new ServiceDeclaration(new ServiceName("checkout-service"), Checkout),
        new ServiceDeclaration(new ServiceName("checkout-batch"), Checkout),
        new ServiceDeclaration(new ServiceName("billing-service"), Billing),
    ]);

    [Fact]
    public void Each_team_declaring_a_caller_of_a_broken_operation_is_told_of_its_own_services_only()
    {
        var notices = ConsumerNoticing.NoticesOf(Comparison(42, null, Changed("refunds.create", "breaking"), Changed("payments.capture", "breaking")),
            Consumers(("refunds.create", ["checkout-service", "billing-service", "unknown-service"]), ("payments.capture", ["checkout-batch"])), Declared, ApiSubscriptions.None);

        Assert.Equal(
            ["checkout-team: refunds.create=checkout-service payments.capture=checkout-batch", "billing-team: refunds.create=billing-service"],
            notices.Select(Text));
        Assert.All(notices, notice => Assert.Equal(ProposedAt, notice.Notice.Heading.NoticedAt));
    }

    [Theory]
    [InlineData("compatible")]
    [InlineData("risky")]
    public void A_change_that_breaks_nothing_notifies_nobody(string verdict)
    {
        Assert.Empty(ConsumerNoticing.NoticesOf(Comparison(42, null, Changed("refunds.create", verdict)), Consumers(("refunds.create", ["checkout-service"])), Declared, ApiSubscriptions.None));
    }

    [Fact]
    public void A_merged_version_notifies_nobody_the_notice_comes_before_the_merge()
    {
        Assert.Empty(ConsumerNoticing.NoticesOf(Comparison(42, ProposedAt.AddHours(1), Changed("refunds.create", "breaking")),
            Consumers(("refunds.create", ["checkout-service"])), Declared, ApiSubscriptions.None));
    }

    [Fact]
    public void A_broken_operation_no_service_calls_or_that_no_team_declares_a_caller_of_notifies_nobody()
    {
        Assert.Empty(ConsumerNoticing.NoticesOf(Comparison(42, null, Changed("methods.list", "breaking"), Changed("refunds.create", "breaking")),
            Consumers(("refunds.create", ["unknown-service"])), Declared, ApiSubscriptions.None));
    }

    [Fact]
    public void The_same_operations_of_the_same_proposal_are_noticed_once_whatever_their_date_or_services()
    {
        var kept = TeamNotices.Of([Notice(42, ProposedAt, ("refunds.create", ["checkout-service"]))]);

        Assert.True(kept.HasNoticed(Notice(42, ProposedAt.AddDays(1), ("refunds.create", ["checkout-service", "checkout-batch"]))));
        Assert.False(kept.HasNoticed(Notice(42, ProposedAt.AddDays(1), ("refunds.create", ["checkout-service"]), ("payments.capture", ["checkout-batch"]))));
        Assert.False(kept.HasNoticed(Notice(43, ProposedAt, ("refunds.create", ["checkout-service"]))));
        Assert.False(TeamNotices.None.HasNoticed(Notice(42, ProposedAt, ("refunds.create", ["checkout-service"]))));
    }

    [Fact]
    public void Back_to_operations_noticed_before_the_last_notice_is_new_again()
    {
        var kept = TeamNotices.Of(
        [
            Notice(42, ProposedAt, ("refunds.create", ["checkout-service"])),
            Notice(42, ProposedAt.AddDays(1), ("refunds.create", ["checkout-service"]), ("payments.capture", ["checkout-batch"])),
        ]);

        Assert.False(kept.HasNoticed(Notice(42, ProposedAt.AddDays(2), ("refunds.create", ["checkout-service"]))));
    }

    [Fact]
    public void The_notices_read_the_most_recent_first()
    {
        var kept = TeamNotices.Of(
        [
            Notice(42, ProposedAt, ("refunds.create", ["checkout-service"])),
            Notice(43, ProposedAt.AddDays(1), ("refunds.create", ["checkout-service"])),
            Notice(44, ProposedAt.AddDays(1), ("refunds.create", ["checkout-service"])),
        ]);

        Assert.Equal([44, 43, 42], kept.MostRecentFirst().Select(notice => notice.Heading.Version.Proposal.PullRequest.Number.Value));
    }

    private static string Text(TeamNotice notice) => notice.Team.Value + ": " + string.Join(' ', notice.Notice.Operations.Select(operation =>
        operation.Operation.Identifier!.Text + "=" + string.Join(',', operation.Services.Select(service => service.Text))));

    private static VersionComparison Comparison(int pullRequest, DateTimeOffset? mergedAt, params ChangedOperation[] changes) => new(
        new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(Key(pullRequest),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/" + pullRequest), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                new ComparisonPrint(new OperationsPrint("print-2.4.1"), new OperationsPrint("print-3.0.0"))),
            new ComparisonFindings(new ComparisonState(ProposedAt, mergedAt), ChangedOperations.Of(changes))));

    private static PullRequestKey Key(int pullRequest) => new(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(pullRequest));

    private static ChangedOperation Changed(string operation, string verdict) => new(
        Name(operation),
        new OperationChanges([new OperationChange(
            new ChangeSite(new ChangePlace(new MessagePart("request"), ["body", "reason"]), new ChangeFacet(new ChangeKind("required"), new ChangeValue(string.Empty))),
            new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict(verdict)))]));

    private static OperationName Name(string operation) => new(new OperationKey("op " + operation), new OperationId(operation));

    private static OperationConsumers Consumers(params (string Operation, string[] Services)[] consumers) =>
        OperationConsumers.Of(consumers.Select(consumer => KeyValuePair.Create(Name(consumer.Operation).Key, Services(consumer.Services))));

    private static CallingServices Services(string[] services) => CallingServices.Of(services.Select(service => new ServiceName(service)));

    private static ConsumerNotice Notice(int pullRequest, DateTimeOffset at, params (string Operation, string[] Services)[] operations) => new(
        new NoticeHeading(new NoticedVersion(new VersionProposal(new ApiName("acme-payments"), Key(pullRequest)),
            new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0"))), at),
        NoticedOperations.Of(operations.Select(operation => new NoticedOperation(Name(operation.Operation), Services(operation.Services)))));
}
