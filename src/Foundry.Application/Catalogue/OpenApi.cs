using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API open to at least one partner company: its open part, the same for all of them, and its versions whose migration guides
/// the owner team published (FR-609). What a company reads of a guide is its own: a text that names what this company may not
/// read (<see cref="KnownNames"/>) is left out for it alone. Not a use case: shared by the pass that writes the views of the
/// companies and by the tab that tells the owner team what they do not read.
/// </summary>
internal sealed record OpenApi(MaskedDescription Open, PartnerApiContent Content, IReadOnlyList<PublishedVersion> Published)
{
    /// <summary>This API of the catalogue the partners may be told of, but what these masks hide. Dated by the pass that wrote this catalogue.</summary>
    internal static async Task<OpenApi> ReadAsync(
        IPartnerContentSources sources, InternalCatalogue kept, ApiName name, PartnerMasks masks, CancellationToken cancellationToken)
    {
        var entry = kept.Entries.Named(name)!;
        var open = await MaskedDescriptions.ReadAsync(sources, entry, masks, cancellationToken)
            ?? new MaskedDescription(new CatalogueOperationDescription([]), entry.Examples, masks);
        var reviews = await sources.GuideReviewsOfAsync(name, cancellationToken);
        var ends = await sources.ServiceEndsOfAsync(name, cancellationToken);
        return new(open, new PartnerApiContent(name, open.Shown(), open.Shown(PartnerExamples.VerifiedIn(entry.Examples))),
            [.. kept.Comparisons.ToldOf(entry.Api.Identity, ends, DateOnly.FromDateTime(kept.ProjectedAt.UtcDateTime)).Select(comparison => reviews.PublishedFor(comparison, ends)).Where(version => version.Changes.Count > 0)]);
    }

    /// <summary>
    /// The names no partner may read, read once for all these APIs, private ones included: none when a source of names cannot be
    /// read, and none read while no guide is published.
    /// </summary>
    internal static async Task<KnownNames?> NamesAsync(
        IPartnerContentSources sources, InternalCatalogue whole, PartnerCompanies companies, IEnumerable<OpenApi> apis, CancellationToken cancellationToken) =>
        apis.Any(api => api.Published.Count > 0)
        && await sources.TeamNamesAsync(cancellationToken) is { } teams
        && await sources.ConsumersAsync(cancellationToken) is { } consumers
            ? KnownNames.Of(whole, [.. teams, .. consumers], companies)
            : null;

    /// <summary>What the company of this view reads of it.</summary>
    internal PartnerApiContent ReadBy(PartnerCatalogue view, KnownNames? names)
    {
        var internals = KeptFrom(view, names);
        return Content with
        {
            Changes = [.. Published.Select(version => new PartnerVersionChanges(version.Release, Open.Changes.Shown(version, internals).ToValueList())).Where(version => version.Changes.Count > 0)],
        };
    }

    /// <summary>The published changes the company of this view does not read, or not whole.</summary>
    internal IEnumerable<PublishedChange> WithheldFrom(PartnerCatalogue view, KnownNames? names)
    {
        var internals = KeptFrom(view, names);
        return Published.SelectMany(version => Open.Changes.Withheld(version, internals));
    }

    private InternalNames KeptFrom(PartnerCatalogue view, KnownNames? names) => names?.KeptFrom(view, Content.Names()) ?? InternalNames.Unreadable;
}
