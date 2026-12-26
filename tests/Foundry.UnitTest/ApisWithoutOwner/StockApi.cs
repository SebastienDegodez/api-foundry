using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ApisWithoutOwner;

/// <summary>
/// api-stock as a pass of the catalogue keeps it whatever its owner: 6 operations, a description, traffic, an example, an audit, a
/// divergence, and a proposed version that breaks an operation. What a person reads of it while no team owns it is never this detail (A4.2).
/// </summary>
internal static class StockApi
{
    public const string Reserve = "stock.reserve";
    public const string Quantity = "quantity";
    private const string Description = "Le stock des entrepôts";

    public static readonly ApiName Name = new("api-stock");
    private static readonly string[] OtherOperations = ["stock.list", "stock.read", "stock.release", "stock.adjust", "stock.count"];
    private static readonly OperationKey ReserveKey = new("POST /stock/reservations");
    private static readonly DateTimeOffset Pass = new(2026, 12, 12, 8, 0, 0, TimeSpan.Zero);

    public static CatalogueEntry Detailed(ServedApi api, ApiImport import) => new CatalogueEntry(api, import)
        .AuditedAs(CatalogueAudit.Succeeded(new AuditedPrint("sha256:api-stock"), new FindingCounts(3, 7), Pass))
        .ObservedAs(TrafficDivergences.Of(new DivergenceCounts(2, 1, 0), Pass))
        .ExaminedAs(ApiExamples.Of([new DeliveredApiExample(new ExampleOfOperation(ReserveKey, "reservation-nominale"),
            new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), ["dictionary"]), new ExampleEndorsement(new ExampleReviewer("Claire", Pass), Pass)))]));

    public static CatalogueOperationDescription Operations() => new([
        Operation(ReserveKey.Value, Reserve, [new("amount", "body", new("integer", null, null, null), true, NoRule), new(Quantity, "body", new("integer", null, null, null), true, NoRule)]),
        .. OtherOperations.Select(name => Operation("GET /" + name.Replace('.', '/'), name, []))])
    {
        Description = Description,
    };

    public static VersionComparison ProposedBreaking() => new(
        new ComparisonSubject(Name, new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/checkout-api"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/checkout-api/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("1.4.0"), new ApiVersion("2.0.0")),
                new ComparisonPrint(new OperationsPrint("sha256:1.4.0"), new OperationsPrint("sha256:2.0.0"))),
            new ComparisonFindings(ComparisonState.ProposedAt(Pass), ChangedOperations.Of([new ChangedOperation(new OperationName(ReserveKey, new OperationId(Reserve)), new OperationChanges([
                new OperationChange(new ChangeSite(new ChangePlace(new MessagePart("request"), []), new ChangeFacet(new ChangeKind("operation"), new ChangeValue(string.Empty))),
                    new ChangeJudgement(new ChangeSign("removed"), new ChangeVerdict("breaking")))]))]))));

    private static CatalogueFieldRules NoRule => new([], null, null, null, null, null, null, null);

    private static CatalogueOperation Operation(string key, string name, IReadOnlyList<CatalogueField> fields) => new(key, name, null, [.. fields]);
}
