using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientMigrationSources"/> (FR-505): asks the Foundry instance, with the person's identity, for the
/// « Changements » page of the API (<c>GET /api/portal/apis/{name}/changes</c>), each change with the verdict of the portal, and for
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
        var page = await foundry.ApiChangesAsync(api.Value, cancellationToken);
        return new MigrationComparisons([.. List(page.Path("comparisons")).Where(comparison => Text(comparison, "currentVersion") != Text(comparison, "proposedVersion"))
            .Select(comparison => Comparison(api, comparison))]);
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
        new ComparisonReading(StandingOf(comparison), new ClassifiedChanges([.. List(comparison.Path("operations")).SelectMany(ChangesOf)])));

    /// <summary>A version proposed stays so whatever could be classified; a state of another kind is not taken for a merge.</summary>
    private static ComparisonStanding StandingOf(JsonTree comparison) => (Text(comparison, "state"), comparison.Path("unavailable").AsBoolean(true)) switch
    {
        ("merged", false) => ComparisonStanding.Merged,
        ("merged", true) => ComparisonStanding.Unclassified,
        _ => ComparisonStanding.Proposed,
    };

    private static IEnumerable<ClassifiedChange> ChangesOf(JsonTree operation)
    {
        var changed = new MigratedOperation(Text(operation, "operation"), OperationAddress.Of(Text(operation, "key")));
        return List(operation.Path("changes")).Select(change => new ClassifiedChange(
            new ChangedPlace(changed, new ChangedPart(Part(change.Path("part")), List(change.Path("location")).Select(step => step.AsText()).ToValueList())),
            new ClassifiedFact(new ChangedFact(Text(change, "kind"), change.Path("value").AsText(string.Empty)), new ChangeRuling(Text(change, "sign"), Text(change, "verdict")))));
    }

    private static IEnumerable<JsonTree> List(JsonTree list) => list.IsArray ? list.Elements() : throw new MigrationSourceUnreadableException();

    /// <summary>The part of a change, empty for the operation itself.</summary>
    private static string Part(JsonTree part) => part.IsTextual ? part.AsText() : throw new MigrationSourceUnreadableException();

    private static string Text(JsonTree tree, string name) => tree.Path(name).AsText(string.Empty) is { Length: > 0 } text ? text : throw new MigrationSourceUnreadableException();
}
