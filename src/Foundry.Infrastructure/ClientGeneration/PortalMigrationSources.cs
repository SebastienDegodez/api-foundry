using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientMigrationSources"/> (FR-505): asks the Foundry instance, with the person's identity, for the
/// « Changements » page of the API (<c>GET /api/portal/apis/{name}/changes</c>), each change with the verdict of the portal and
/// its migration guide once published, and for
/// the contract of the version aimed at (<c>GET /api/portal/apis/{name}/client-contract?version=</c>). A refusal of the instance
/// passes as it is (<see cref="FoundryRefusedException"/>). An answer that lacks what tells its meaning, the list, the state, the
/// verdict of a change, is no answer of the portal (<see cref="MigrationSourceUnreadableException"/>).
/// </summary>
internal sealed class PortalMigrationSources(FoundryInstance foundry, IContractOperations reader) : IClientMigrationSources
{
    private const string VersionNotServed = "ContractVersionNotServed";

    public async Task<MigrationComparisons> ComparisonsOfAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        return new MigrationComparisons([.. (await EveryComparisonAsync(api, cancellationToken)).Where(comparison => Text(comparison, "currentVersion") != Text(comparison, "proposedVersion"))
            .Select(comparison => Comparison(api, comparison))]);
    }

    /// <summary>The comparisons of every page; an older Foundry answers them all at once, without a page. A page without a row is the last, whatever its total.</summary>
    private async Task<List<JsonTree>> EveryComparisonAsync(ApiName api, CancellationToken cancellationToken)
    {
        List<JsonTree> comparisons = [];
        var number = 0;
        JsonTree page;
        do
        {
            var answer = await foundry.ApiChangesAsync(api.Value, ++number, cancellationToken);
            var rows = List(answer.Path("comparisons")).ToList();
            comparisons.AddRange(rows);
            page = rows.Count > 0 ? answer.Path("page") : JsonTree.Missing;
        }
        while (page.Path("size").AsLong(0) is > 0 and var size && number * size < page.Path("total").AsLong(0));

        return comparisons;
    }

    public async Task<ServedClientContract> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            var served = await foundry.ClientContractAsync(api.Name.Value, api.Version.Value, cancellationToken);
            var content = Text(served, "content");
            return Text(served, "version") == api.Version.Value ? new ServedClientContract(api, content, PortalClientContracts.OperationsOf(reader, content)) : throw new MigrationSourceUnreadableException();
        }
        catch (FoundryRefusedException refused) when (refused.Reason == VersionNotServed)
        {
            throw new MigrationNotServedException(api);
        }
    }

    private static MigrationComparison Comparison(ApiName api, JsonTree comparison) => new(
        new ClientMigration(new ApiIdentity(api, new ApiVersion(Text(comparison, "currentVersion"))), new ApiVersion(Text(comparison, "proposedVersion"))),
        new ComparisonReading(StandingOf(comparison), ChangesIn([.. List(comparison.Path("operations")).SelectMany(ChangesOf)])));

    private static ClassifiedChanges ChangesIn(IReadOnlyList<(ClassifiedChange Change, GuideCalls? Guide)> changes) => new(
        changes.Select(change => change.Change),
        new PublishedGuides(changes.Where(change => change.Guide is not null).Select(change => KeyValuePair.Create(change.Change, change.Guide!))));

    /// <summary>A version proposed stays so whatever could be classified; a state of another kind is not taken for a merge.</summary>
    private static ComparisonStanding StandingOf(JsonTree comparison) => (Text(comparison, "state"), comparison.Path("unavailable").AsBoolean(true)) switch
    {
        ("merged", false) => ComparisonStanding.Merged,
        ("merged", true) => ComparisonStanding.Unclassified,
        _ => ComparisonStanding.Proposed,
    };

    /// <summary>The changes of an operation, each with the calls of its guide once published.</summary>
    private static IEnumerable<(ClassifiedChange Change, GuideCalls? Guide)> ChangesOf(JsonTree operation)
    {
        var changed = new MigratedOperation(Text(operation, "operation"), OperationAddress.Of(Text(operation, "key")));
        return List(operation.Path("changes")).Select(change => (new ClassifiedChange(
            new ChangedPlace(changed, new ChangedPart(Part(change.Path("part")), List(change.Path("location")).Select(step => step.AsText()).ToValueList())),
            new ClassifiedFact(new ChangedFact(Text(change, "kind"), change.Path("value").AsText(string.Empty)), new ChangeRuling(Text(change, "sign"), Text(change, "verdict")))), GuideOf(change.Path("guide"))));
    }

    /// <summary>The calls of a guide its owner team published; none for one that is not, or that an older Foundry does not tell of.</summary>
    private static GuideCalls? GuideOf(JsonTree guide) => guide.Path("published").AsBoolean(false)
        ? new GuideCalls(guide.Path("calls").Path("before").AsText(string.Empty), guide.Path("calls").Path("after").AsText(string.Empty))
        : null;

    private static IEnumerable<JsonTree> List(JsonTree list) => list.IsArray ? list.Elements() : throw new MigrationSourceUnreadableException();

    /// <summary>The part of a change, empty for the operation itself.</summary>
    private static string Part(JsonTree part) => part.IsTextual ? part.AsText() : throw new MigrationSourceUnreadableException();

    private static string Text(JsonTree tree, string name) => tree.Path(name).AsText(string.Empty) is { Length: > 0 } text ? text : throw new MigrationSourceUnreadableException();
}
