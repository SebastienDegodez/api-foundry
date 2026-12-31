using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectCatalogueCommand"/>: reads every REST, Events and GraphQL API Microcks serves with its
/// protocol, its owner (API ownership rule) and its import date (<see cref="IServedApiOwnerships"/>), and writes the internal
/// view of the catalogue, one entry per API name, dated by the clock of the pass (FR-101, FR-102); when Microcks does not
/// answer, the pass fails and writes nothing, so the last catalogue stays. Each REST entry kept is measured by
/// <see cref="RestApiIndicators"/>: audited when its contract changed (EP-001-S03), dated by the pass: the internal view
/// keeps its dated summary, or the date of its failure beside its last successful summary, and nothing else of it; an
/// Events or GraphQL entry is never audited and keeps no divergence, since Microcks holds no OpenAPI contract of it
/// (EP-001-S16, Q1). Each
/// version a pull request open on a repository bound to the API's team proposes is compared with the version in force by
/// <c>diff.classifier v1</c> (<see cref="ProposedVersionPass"/>), dated by the pass (FR-301, NFR-03), starting from the
/// comparisons the previous pass kept, whatever fails for one API told once the catalogue is written (<see cref="VersionsNotComparedException"/>); the replays the previous pass kept stay as long as a comparison of their version stays
/// (FR-302, <see cref="PrepareVersionReplaysUseCase"/> opens them later in the pass); each version a comparison proposes
/// that Microcks holds is available on the mock since the first pass that saw it there (FR-305); the calls of each version by calling service
/// the last count kept stay until <see cref="ProjectVersionCallsUseCase"/> counts them again later in the pass (FR-305), and the examples
/// kept of an API whose version did not change until <see cref="ProjectApiExamplesUseCase"/> reads them again (FR-104); the
/// versions the passes saw in force are remembered for good (FR-405). Each entry keeps the contract / traffic divergences its port counts in the
/// traffic of the window that ends at the pass (<see cref="ITrafficDivergencesGateway"/>, EP-001-S10): a REST API none of whose
/// traffic was counted there has no traffic observed. Then each contract Proposal and decision proposed from traffic
/// (<see cref="IProposedApisGateway"/>) lists an API without contract, for a name Microcks does not hold, neither audited
/// nor compared, with the dated review and the shape of its proposed contract (EP-001-S15, FR-107).
/// </summary>
public sealed class ProjectCatalogueUseCase(
    IServedApiOwnerships ownership,
    IProposedVersionSources sources,
    ICatalogueStoreGateway store,
    TimeProvider clock,
    IProposedApisGateway proposedApis)
{
    public async Task HandleAsync(ProjectCatalogueCommand command, CancellationToken cancellationToken)
    {
        // Dated before Microcks is read: a contract imported in between is known to be more recent than this pass.
        var now = clock.GetUtcNow();
        var last = await store.ReadAsync(cancellationToken);
        var owned = await ownership.ServedAsync(cancellationToken);
        var entries = CatalogueEntries.MostRecentOf(owned.Select(api =>
            new CatalogueEntry(new ServedApi(api.Api, api.Protocol), new ApiImport(api.Owner, api.Origin()))));
        var measured = CatalogueEntries.Of(await RestApiIndicators.MeasuredAsync(sources, entries, last, now, cancellationToken), FirstVersionsOf(entries));
        var compared = await RestApiIndicators.ComparedAsync(sources, entries, owned, last, now, cancellationToken);
        var comparisons = compared.Comparisons;
        var proposed = await proposedApis.ProposedAsync(cancellationToken);
        var followUps = new ProposedFollowUps(
            (last?.Replays ?? VersionReplays.None).KeptFor(comparisons),
            new CalendarFacts(
                (last?.Availabilities ?? MockAvailabilities.None).SeenAt(comparisons, owned.Select(api => api.Api).ToHashSet(), now),
                last?.VersionCalls ?? VersionCalls.None));
        var next = InternalCatalogue.Of(measured.With(proposed.Select(WithoutContract)), new CataloguePass(now, new ProposedVersions(comparisons, followUps)))
            .WithExamplesOf(last)
            .RememberingInForce(last);

        // The write of the internal view is the one write of the pass: it takes the stop token, refuses a stop of the host before it writes, and ends the pass.
        await store.WriteAsync(next, cancellationToken);
        compared.ThrowIfSomeFailed();
    }

    /// <summary>The API without contract a contract proposed from traffic stands for, owned by the team that received it.</summary>
    private static CatalogueEntry WithoutContract(ProposedApiRecord proposed) => CatalogueEntry.WithoutContract(
        new ServedApi(ApiIdentity.Of(proposed.Api, proposed.Version), ApiProtocol.Rest),
        ApiOwner.Of([proposed.TeamSpace]),
        new ContractProposal(
            new ProposalReview(proposed.State, new ReviewDates(proposed.ProposedAt, proposed.DecidedAt)),
            new ProposedShape([.. proposed.Operations.Select(operation => new ShapeOperation(
                new ShapeRoute(operation.Method, operation.Path),
                [.. operation.Fields.Select(field => new ShapeField(new FieldSpot(field.Place, field.Path), new FieldKind(field.Required, [.. field.Types])))]))])));

    /// <summary>The names of these entries Microcks holds in one version alone.</summary>
    private static IEnumerable<ApiName> FirstVersionsOf(CatalogueEntries entries) =>
        entries.Select(entry => entry.Api.Identity.Name).Where(entries.IsFirstVersion);
}
