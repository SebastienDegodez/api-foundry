using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API open to at least one partner company: its open part, the same for all of them, and its versions whose migration guides
/// the owner team published (FR-609). What a company reads of a guide is its own: a text that names what this company may not
/// read (<see cref="KnownNames"/>) is left out for it alone, as is a licence (EP-006-S10). Those names are prepared for a company only when there is one to judge.
/// </summary>
internal sealed record OpenApi(MaskedDescription Open, PartnerApiContent Content, IReadOnlyList<PublishedVersion> Published)
{
    /// <summary>What the company of this view reads of it.</summary>
    internal PartnerApiContent ReadBy(PartnerCatalogue view, KnownNames? names) => NeedsNames ? ReadBeside(KeptFrom(view, names)) : Content;

    /// <summary>Whether it holds a text judged by the names a company may not read: a published guide, or a licence.</summary>
    internal bool NeedsNames => Published.Count > 0 || Content.Contract.License is not null;

    /// <summary>The published changes the company of this view does not read, or not whole.</summary>
    internal IEnumerable<PublishedChange> WithheldFrom(PartnerCatalogue view, KnownNames? names)
    {
        var internals = KeptFrom(view, names);
        return Published.SelectMany(version => Open.Changes.Withheld(version, internals));
    }

    private PartnerApiContent ReadBeside(InternalNames internals) => Content with
    {
        Contract = Content.Contract.License is { } license && internals.ToldBy(license.Text) ? Content.Contract with { License = null } : Content.Contract,
        Changes = [.. Published.Select(version => new PartnerVersionChanges(version.Release, Open.Changes.Shown(version, internals).ToValueList())).Where(version => version.Changes.Count > 0)],
    };

    private InternalNames KeptFrom(PartnerCatalogue view, KnownNames? names) => names?.KeptFrom(view, Content.Names()) ?? InternalNames.Unreadable;
}
