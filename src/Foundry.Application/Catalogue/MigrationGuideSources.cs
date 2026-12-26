using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the use cases of the migration guides read of the last pass (FR-304): the guides proposed for the breaking changes
/// of the comparisons kept of an API, their calls drawn from the requests of its verified examples and
/// the types its contract gives the fields of these requests, and the owner team the caller reviews for, the first team
/// of the API the caller belongs to; none for an API of an unknown owner, or a caller of no owner team. One no team owns is refused with <see cref="ApiWithoutOwnerException"/> (A4.2). Takes its ports as arguments; reads neither Microcks nor the forge nor the traffic.
/// </summary>
internal static class MigrationGuideSources
{
    /// <summary>The guides of the API and the owner team the caller reviews for.</summary>
    internal static async Task<ProposedGuides> ProposedAsync(
        IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, ApiName api, IReadOnlyList<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var kept = await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken);
        if (kept?.Entries.Named(api) is not { } entry)
        {
            return new ProposedGuides(null, []);
        }

        kept.RequireOwned(api);
        var requests = await operations.ExampleRequestsOfAsync(entry.Api.Identity, cancellationToken);
        var described = await operations.ReadAsync(entry.Api.Identity, cancellationToken);
        var team = entry.Import.Owner.Teams.FirstOrDefault(teams.Contains);
        return new ProposedGuides(team, MigrationGuides.ProposedFor(kept.Comparisons.Of(api), entry.Examples, ExampleCalls.Of(requests, described)));
    }

    /// <summary>The guides of the API, without their calls, as the published guides name them.</summary>
    internal static async Task<IReadOnlyList<MigrationGuide>> NamedAsync(IKeptCatalogueGateway catalogue, ApiName api, IReadOnlyList<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var kept = await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken);
        kept.RequireOwned(api);
        return kept is null ? [] : MigrationGuides.ProposedFor(kept.Comparisons.Of(api), ApiExamples.None, []);
    }
}

/// <summary>The owner team the caller reviews for, none when they belong to none, and the guides proposed of the API.</summary>
internal sealed record ProposedGuides(TeamSpaceId? Team, IReadOnlyList<MigrationGuide> Guides)
{
    /// <summary>The guide of this identifier the caller may review; none when no such guide is proposed or the caller owns none.</summary>
    internal MigrationGuide? Reviewable(MigrationGuideId id) => Team is null ? null : Guides.FirstOrDefault(guide => guide.Id == id);
}
