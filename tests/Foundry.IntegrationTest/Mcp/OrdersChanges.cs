using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// The past of acme-orders, of orders-team, as the passes kept it: 3.0.0 is in force since the merge of the pull request n°12,
/// which 4.0.0, only proposed since, replaced on the page. From 2.3.0 to 3.0.0, createOrder requires customerId, its guide
/// published with calls an agent may read; it loses coupon, its guide in review; it gains note, compatible; and cancelOrder is
/// removed, its guide published with a call that holds a value of a dictionary (<see cref="DictionaryValue"/>).
/// </summary>
internal static class OrdersChanges
{
    public const string Api = "acme-orders";

    /// <summary>An API of checkout-team whose 2.0.0 is proposed to replace 1.0.0.</summary>
    public const string CartApi = "acme-cart";

    public const string Guide = "Envoyez customerId, l'identifiant du client.\nIl est dans la réponse de createCustomer.";

    /// <summary>A value of a dictionary of orders-team a published guide holds: a person reads it, no agent does (NFR-02).</summary>
    public const string DictionaryValue = "DICO-TEMOIN-8842";

    private static readonly DateTimeOffset Pass = new(2026, 12, 8, 11, 20, 0, TimeSpan.Zero);
    private static readonly TeamSpaceId OrdersTeam = new("orders-team");
    private static readonly OperationChange CustomerId = Change("request", ["body", "customerId"], "required", "added", "breaking");
    private static readonly OperationChange Cancel = Change(string.Empty, [], "operation", "removed", "breaking");
    private static readonly OperationName CreateOrder = new(new OperationKey("POST /orders"), new OperationId("createOrder"));
    private static readonly OperationName CancelOrder = new(new OperationKey("DELETE /orders/{id}"), new OperationId("cancelOrder"));

    private static readonly VersionComparison Merged = Comparison(12, "2.3.0", "3.0.0", new ComparisonState(Pass.AddDays(-7), Pass.AddDays(-6)),
    [
        new ChangedOperation(CreateOrder, new OperationChanges(
        [
            CustomerId,
            Change("request", ["body", "coupon"], "property", "removed", "breaking"),
            Change("request", ["body", "note"], "property", "added", "compatible"),
        ])),
        new ChangedOperation(CancelOrder, new OperationChanges([Cancel])),
    ]);

    public static CatalogueEntry Entry { get; } = new(new ServedApi(ApiIdentity.Of(Api, "3.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([OrdersTeam]), new ImportDate(Pass.AddDays(-6))));

    public static VersionsInForce InForce { get; } = VersionsInForce.Of([ApiIdentity.Of(Api, "2.3.0"), ApiIdentity.Of(Api, "3.0.0")], []);

    public static VersionComparisons Comparisons { get; } = VersionComparisons
        .Of([Comparison(15, "3.0.0", "4.0.0", ComparisonState.ProposedAt(Pass), [new ChangedOperation(CreateOrder, new OperationChanges([Change("request", ["body", "total"], "property", "removed", "breaking")]))]),
            Comparison(4, "1.0.0", "2.0.0", ComparisonState.ProposedAt(Pass), [new ChangedOperation(CreateOrder, new OperationChanges([CustomerId]))], CartApi)])
        .Replacing([Merged]);

    public static async Task PublishGuidesAsync(IMigrationGuideJournalGateway journal)
    {
        await journal.RecordAsync(new ApiName(Api), Published(CreateOrder, CustomerId, Guide,
            new MigrationCalls(new GuideExample("commande simple", new GuideValues(false, ["contract"])), new CallPair("new() { Total = 1250 }", "new() { Total = 1250, CustomerId = \"c-1\" }"))), CancellationToken.None);
        await journal.RecordAsync(new ApiName(Api), Published(CancelOrder, Cancel, "Annulez par le service client.",
            new MigrationCalls(new GuideExample("annulation", new GuideValues(false, ["dictionary"])), new CallPair($"client.Orders[\"{DictionaryValue}\"].DeleteAsync()", null))), CancellationToken.None);
    }

    private static MigrationGuideReview Published(OperationName operation, OperationChange change, string explanation, MigrationCalls calls) => new(
        MigrationGuideId.Of(Merged, new NamedChange(operation, change)),
        new GuideVerdict(new GuideReviewer(OrdersTeam, Pass.AddDays(-5)), new PublishedGuide(new GuideExplanation(explanation), calls)));

    private static VersionComparison Comparison(int number, string current, string proposed, ComparisonState state, ChangedOperation[] changes, string api = Api) => new(
        new ComparisonSubject(new ApiName(api), new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/orders-contracts"), new PullRequestNumber(number)),
            new PullRequestHead(new Uri("https://github.com/acme/orders-contracts/pull/" + number), new CommitId("c0ffee1")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion(current), new ApiVersion(proposed)), new ComparisonPrint(new OperationsPrint("sha256:" + current), new OperationsPrint("sha256:" + proposed))),
            new ComparisonFindings(state, ChangedOperations.Of(changes))));

    private static OperationChange Change(string part, string[] location, string kind, string sign, string verdict) => new(
        new ChangeSite(new ChangePlace(new MessagePart(part), [.. location]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(string.Empty))),
        new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict(verdict)));
}
