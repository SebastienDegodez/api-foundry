using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What a pass of the projection measures of the REST APIs of the catalogue, whose contract is an OpenAPI one: the audit
/// of each contract that changed (<see cref="IProposedVersionSources.AuditOfAsync"/>, EP-001-S03), dated by the pass, the contract / traffic
/// divergences counted in the window of traffic that ends at the pass (<see cref="IProposedVersionSources.CountedUntilAsync"/>,
/// EP-001-S10), and the comparison of the versions the pull requests of their bound repositories propose
/// (<see cref="ProposedVersionPass"/>, FR-301). An Events API is compared too, by its AsyncAPI contract, and a GraphQL one, by its
/// schema; of which Microcks holds no OpenAPI contract, neither is ever audited and keeps no divergence (EP-001-S16, Q1). Holds no port field: it reads through the one
/// sources port its caller gives it as an argument.
/// </summary>
internal static class RestApiIndicators
{
    /// <summary>
    /// Each entry with the state of its audit at this pass, starting from the one <paramref name="last"/> kept, and the
    /// divergences counted for it: a REST API none of whose traffic was counted has no traffic observed, as far as the pass could read.
    /// </summary>
    public static async Task<IReadOnlyList<CatalogueEntry>> MeasuredAsync(
        IProposedVersionSources sources, CatalogueEntries entries, InternalCatalogue? last, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var observed = await ObservedUntilAsync(sources, now, cancellationToken);
        var measured = new List<CatalogueEntry>();
        foreach (var entry in entries)
        {
            measured.Add(Observed(await AuditedAsync(sources.AuditOfAsync, entry, last?.AuditOf(entry) ?? CatalogueAudit.None, now, cancellationToken), observed));
        }

        return measured;
    }

    /// <summary>
    /// The comparisons of the versions proposed for the entries of every protocol but gRPC, whose contracts Foundry does not compare yet, at this pass, starting from those <paramref name="last"/>
    /// kept, each API with the bound repositories of every version of its name.
    /// </summary>
    public static Task<ComparedVersionsOfPass> ComparedAsync(
        IProposedVersionSources sources, CatalogueEntries entries, IReadOnlyList<ServedApiOwnership> owned, InternalCatalogue? last, DateTimeOffset now, CancellationToken cancellationToken) =>
        ProposedVersionPass.CompareAsync(
            sources,
            [.. entries.Where(entry => !entry.Api.ServesGrpc()).Select(entry => new BoundApi(entry.Api.Identity, BoundRepositoriesOf(owned, entry.Api.Identity.Name)) { ServesEvents = entry.Api.ServesEvents(), ServesGraphQl = entry.Api.ServesGraphQl() })],
            last?.Comparisons ?? VersionComparisons.None,
            now,
            cancellationToken);

    /// <summary>
    /// The entry with the state of its audit after the audit of its contract at this pass; an Events or GraphQL API, whose
    /// contract is no OpenAPI one, is never audited and keeps no audit.
    /// </summary>
    private static async Task<CatalogueEntry> AuditedAsync(Func<ApiIdentity, ApiOwner, string?, CancellationToken, ValueTask<CatalogueAuditSummary>> auditOf, CatalogueEntry entry, CatalogueAudit audit, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!entry.Api.HasOpenApiContract())
        {
            return entry;
        }

        var answer = await auditOf(entry.Api.Identity, entry.Import.Owner, audit.PrintToCompare()?.Digest, cancellationToken);
        return entry.AuditedAs(answer switch
        {
            { Outcome: CatalogueAuditOutcome.Audited, Print: { } print } => CatalogueAudit.Succeeded(new AuditedPrint(print), new FindingCounts(answer.Errors, answer.Warnings), now),
            { Outcome: CatalogueAuditOutcome.Failed } => audit.Failed(now),
            _ => audit,
        });
    }

    /// <summary>
    /// The entry with the divergences counted for it; an Events or GraphQL API, whose traffic the counts never measure
    /// against an OpenAPI contract, keeps none (Q1).
    /// </summary>
    private static CatalogueEntry Observed(CatalogueEntry entry, Func<ApiIdentity, TrafficDivergences> observed) =>
        entry.Api.HasOpenApiContract() ? entry.ObservedAs(observed(entry.Api.Identity)) : entry;

    /// <summary>The divergences of an API in the traffic counted in the window that ends at the pass; for each, an API without any included, whether the pass read it whole.</summary>
    private static async Task<Func<ApiIdentity, TrafficDivergences>> ObservedUntilAsync(IProposedVersionSources sources, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var read = await sources.CountedUntilAsync(now, cancellationToken);
        var observed = read.Apis.ToDictionary(
            counted => counted.Api,
            counted => TrafficDivergences.Of(new DivergenceCounts(counted.Breaking, counted.NonBreaking, counted.Accepted), counted.CheckedAt, counted.Operations)
                .Seeing(SeenDivergences.Of(counted.Unaccepted.Select(Seen))));
        return api => read.ReadWhole ? DivergencesOf(api) : DivergencesOf(api).ReadInPart();

        TrafficDivergences DivergencesOf(ApiIdentity api) => observed.GetValueOrDefault(api, TrafficDivergences.NotObserved);
    }

    /// <summary>A divergence no team accepted, as the catalogue keeps it (EP-001-S21).</summary>
    private static SeenDivergence Seen(SeenApiDivergence seen) =>
        new(new DivergenceSighting(seen.Operation, new DivergenceFinding(seen.Rule, new DivergenceSite(seen.Part, seen.Field))), seen.SeenAt);

    /// <summary>The bound repositories of every version of this name.</summary>
    private static IReadOnlyList<RepositoryName> BoundRepositoriesOf(IEnumerable<ServedApiOwnership> owned, ApiName name) =>
        [.. owned.Where(api => api.Api.Name == name).SelectMany(api => api.BoundRepositories).Distinct()];
}
