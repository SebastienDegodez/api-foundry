using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API open to at least one partner company: its open part, the same for all of them, and its versions whose migration guides
/// the owner team published (FR-609). What a company reads of a text is its own: one of the contract, of its licence (EP-006-S10), of a
/// guide or the name of an example that names what this company may not read (<see cref="KnownNames"/>) is left out for it alone.
/// Those names are prepared once for a company, and only when there is a text to judge.
/// </summary>
internal sealed record OpenApi(MaskedDescription Open, PartnerApiContent Content, IReadOnlyList<PublishedVersion> Published)
{
    /// <summary>What the company of this view reads of it.</summary>
    internal PartnerApiContent ReadBy(PartnerCatalogue view, KnownNames? names) => NeedsNames ? ReadBeside(KeptFrom(view, names)) : Content;

    /// <summary>Whether it holds a text judged by the names a company may not read.</summary>
    internal bool NeedsNames => Published.Count > 0 || Texts().Any();

    /// <summary>What at least one of the companies of these views does not read of it, or not whole, each text and each change once.</summary>
    internal (int Texts, int Changes) WithheldFrom(IEnumerable<PartnerCatalogue> views, KnownNames? names)
    {
        List<InternalNames> kept = [.. views.Select(view => KeptFrom(view, names))];
        return (
            Texts().Count(text => kept.Exists(internals => text.Any(internals.ToldBy))),
            kept.SelectMany(internals => Published.SelectMany(version => Open.Changes.Withheld(version, internals))).Distinct().Count());
    }

    private PartnerApiContent ReadBeside(InternalNames internals) => Content with
    {
        Contract = Content.Contract.Without(internals.ToldBy),
        Examples = PartnerExamples.Of(Content.Examples.All.Where(example => !internals.ToldBy(example.Example.Name))),
        Changes = [.. Published.Select(version => new PartnerVersionChanges(version.Release, Open.Changes.Shown(version, internals).ToValueList())).Where(version => version.Changes.Count > 0)],
    };

    private IEnumerable<IReadOnlyList<string>> Texts() => ContractTexts.Of(Content.Contract).Concat(Content.Examples.All.Select(example => (IReadOnlyList<string>)[example.Example.Name]));

    private InternalNames KeptFrom(PartnerCatalogue view, KnownNames? names) => names?.KeptFrom(view, Content.Names()) ?? InternalNames.Unreadable;
}
