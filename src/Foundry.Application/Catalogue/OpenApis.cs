using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What is read to tell what the partner companies read of the APIs open to them (<see cref="OpenApi"/>), shared by the pass that
/// writes their views and by the tab that tells the owner team what they do not read. Takes its ports as arguments.
/// </summary>
internal static class OpenApis
{
    /// <summary>This API of the catalogue the partners may be told of, but what these masks hide. Dated by the pass that wrote this catalogue. The changes of an Events API are not told: no mask hides a field of a message.</summary>
    internal static async Task<OpenApi> ReadAsync(
        IPartnerContentSources sources, InternalCatalogue kept, ApiName name, PartnerMasks masks, CancellationToken cancellationToken)
    {
        var entry = kept.Entries.Named(name)!;
        var open = await MaskedDescriptions.ReadAsync(sources, entry, masks, cancellationToken)
            ?? new MaskedDescription(new CatalogueOperationDescription([]), entry.Examples, masks);
        var reviews = await sources.GuideReviewsOfAsync(name, cancellationToken);
        var ends = await sources.ServiceEndsOfAsync(name, cancellationToken);
        return new OpenApi(open, new PartnerApiContent(name, open.Shown(), open.Shown(PartnerExamples.VerifiedIn(entry.Examples))),
            [.. (entry.Api.HasOpenApiContract() ? kept.Comparisons : VersionComparisons.None).ToldOf(name, ends, DateOnly.FromDateTime(kept.ProjectedAt.UtcDateTime)).Select(comparison => reviews.PublishedFor(comparison, ends)).Where(version => version.Changes.Count > 0)]);
    }

    /// <summary>
    /// The names no partner may read, read once for all these APIs, private ones included: none when a source of names cannot be
    /// read, and none read while no text is judged by them.
    /// </summary>
    internal static async Task<KnownNames?> NamesAsync(
        IPartnerContentSources sources, InternalCatalogue whole, PartnerCompanies companies, IEnumerable<OpenApi> apis, CancellationToken cancellationToken) =>
        apis.Any(api => api.NeedsNames) ? await EveryNameAsync(sources, whole, companies, cancellationToken) : null;

    /// <summary>The names nobody outside may read, private APIs included; none when a source of names cannot be read.</summary>
    internal static async Task<KnownNames?> EveryNameAsync(
        IInternalNameSources sources, InternalCatalogue whole, PartnerCompanies companies, CancellationToken cancellationToken) =>
        await sources.TeamNamesAsync(cancellationToken) is { } teams ? await EveryNameAsync(sources, whole, companies, teams, cancellationToken) : null;

    /// <summary>The same, once the names of the teams were read.</summary>
    internal static async Task<KnownNames?> EveryNameAsync(
        IInternalNameSources sources, InternalCatalogue whole, PartnerCompanies companies, IReadOnlyList<string> teams, CancellationToken cancellationToken) =>
        await sources.ConsumersAsync([.. whole.Entries.Select(entry => entry.Api.Identity.Name)], cancellationToken) is { } consumers
            ? KnownNames.Of(whole, [.. teams, .. consumers], companies)
            : null;
}
