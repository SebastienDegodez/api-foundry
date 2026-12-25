using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API open to at least one partner company: its open part, the same for all of them, and its versions whose migration guides
/// the owner team published (FR-609). What a company reads of a guide is its own: a text that names what this company may not
/// read (<see cref="KnownNames"/>) is left out for it alone. Those names are prepared for a company only when a guide is published.
/// </summary>
internal sealed record OpenApi(MaskedDescription Open, PartnerApiContent Content, IReadOnlyList<PublishedVersion> Published)
{
    /// <summary>What the company of this view reads of it.</summary>
    internal PartnerApiContent ReadBy(PartnerCatalogue view, KnownNames? names) => Published.Count == 0 ? Content : Content with { Changes = ChangesFor(view, names) };

    /// <summary>The published changes the company of this view does not read, or not whole.</summary>
    internal IEnumerable<PublishedChange> WithheldFrom(PartnerCatalogue view, KnownNames? names)
    {
        var internals = KeptFrom(view, names);
        return Published.SelectMany(version => Open.Changes.Withheld(version, internals));
    }

    private IReadOnlyList<PartnerVersionChanges> ChangesFor(PartnerCatalogue view, KnownNames? names)
    {
        var internals = KeptFrom(view, names);
        return [.. Published.Select(version => new PartnerVersionChanges(version.Release, Open.Changes.Shown(version, internals).ToValueList())).Where(version => version.Changes.Count > 0)];
    }

    private InternalNames KeptFrom(PartnerCatalogue view, KnownNames? names) => names?.KeptFrom(view, Content.Names()) ?? InternalNames.Unreadable;
}
