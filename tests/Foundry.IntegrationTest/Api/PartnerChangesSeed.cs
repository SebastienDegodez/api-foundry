using Foundry.Application.Catalogue;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What the instance kept of acme-payments v2.3.0 of payments-team when Léa and Ana open their portals (FR-609): open to Lumen
/// Bank alone, internalRiskScore masked, called by checkout-service, and the pull request n°42 proposing v3.0.0, where reason
/// becomes required in refunds.create and internalRiskScore changes type, their guides published on 2026-12-15 and 2026-12-16;
/// the v2.3.0 is served until 2027-03-31. Lucas administers payments-team.
/// </summary>
internal static class PartnerChangesSeed
{
    /// <summary>What no partner may read of it.</summary>
    internal static readonly string[] Internal = ["payments-team", "checkout-service", "payments-contracts", "internalRiskScore", "InternalRiskScore", "Inès", "1240", "pull", "2026-12-16", "remboursement-partiel-25-eur"];

    private const string Before = "await client.Refunds.PostAsync(new RefundRequest { Amount = 1250 });";
    private const string After = "await client.Refunds.PostAsync(new RefundRequest { Amount = 1250, Reason = RefundReason.CustomerRequest });";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly OperationKey Refunds = new("POST /refunds");

    internal static async Task WriteAsync(string folder, CancellationToken cancellationToken)
    {
        var refunds = new ChangedOperation(new OperationName(Refunds, new OperationId("refunds.create")), new OperationChanges(
            [Change("request", "reason", "required", string.Empty), Change("201", "internalRiskScore", "type", "string")]));
        var proposal = Proposal(refunds);
        await new FileCatalogueStore(folder).WriteAsync(InternalCatalogue.Of(
            CatalogueEntries.Of([new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Team]), new ImportDate(null)))], []),
            new CataloguePass(LastPass, VersionComparisons.Of([proposal]))), cancellationToken);
        await new FileApiOperationsStore(folder).WriteAsync(Payments,
            new CatalogueOperationDescription([new CatalogueOperation(Refunds.Value, "refunds.create", null, [])]) { Answers = [new CatalogueAnswer(Refunds.Value, "201", ["internalRiskScore"])] },
            new OperationsTraffic(LastPass, [new OperationTraffic(Refunds.Value, 1240, []) { Consumers = [new ConsumerTraffic("checkout-service", 1240)] }]), [], cancellationToken);
        await PublishAsync(folder, proposal, new NamedChange(refunds.Name, refunds.Changes.First()), 15, "Envoyez reason à chaque remboursement.", cancellationToken);
        await PublishAsync(folder, proposal, new NamedChange(refunds.Name, refunds.Changes.Last()), 16, "internalRiskScore devient un texte.", cancellationToken);
        await new FileServiceEndJournal(folder).RecordAsync(Payments.Name, new AnnouncementId(Guid.NewGuid()),
            new ServiceEndAnnouncement(new ServiceEndChange(new ServiceEnd(Payments.Version, new DateOnly(2027, 3, 31)), null), new AnnouncementTrace(Team, LastPass)), cancellationToken);
        var journal = new FilePartnerDecisionJournal(folder);
        var trace = new PartnerDecisionTrace(new PartnerDecider("Inès"), LastPass);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(new PartnerMove(new PartnerOpening(Payments.Name, new PartnerCompanyId("lumen-bank")), PartnerDecisionKind.Opening), trace), cancellationToken);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerMaskDecision(new PartnerMaskMove(
            new ApiMask(Payments.Name, new PartnerMask(new MaskedField(Refunds, new FieldSpot("response 201", "internalRiskScore")), new OperationId("refunds.create"))), PartnerMaskKind.Masking), trace), cancellationToken);
        await new FileRoleJournal(folder).RecordAsync(Team, new RoleDecisionId(Guid.NewGuid()),
            new RoleDecision(new RoleChange(PersonEmail.Named("lucas@example.test")!, new RoleReplacement(null, SpaceRole.Administrator)), new RoleTrace("Thomas", LastPass)), cancellationToken);
    }

    private static Task PublishAsync(string folder, VersionComparison proposal, NamedChange change, int day, string explanation, CancellationToken cancellationToken) =>
        new FileMigrationGuideJournal(folder).RecordAsync(Payments.Name, new MigrationGuideReview(MigrationGuideId.Of(proposal, change), new GuideVerdict(
            new GuideReviewer(Team, new DateTimeOffset(2026, 12, day, 9, 30, 0, TimeSpan.Zero)),
            new PublishedGuide(new GuideExplanation(explanation), new MigrationCalls(new GuideExample("remboursement-partiel-25-eur", false), new CallPair(Before, After))))), cancellationToken);

    private static VersionComparison Proposal(ChangedOperation refunds) => new(
        new ComparisonSubject(Payments.Name, new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(Payments.Version, new ApiVersion("3.0.0")), new ComparisonPrint(new OperationsPrint("sha256:2.3.0"), new OperationsPrint("sha256:3.0.0"))),
            new ComparisonFindings(ComparisonState.ProposedAt(LastPass), ChangedOperations.Of([refunds]))));

    private static OperationChange Change(string part, string field, string kind, string value) => new(
        new ChangeSite(new ChangePlace(new MessagePart(part), ["body", field]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(value))),
        new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")));
}
