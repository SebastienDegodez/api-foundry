using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The openings the import of a partner company proposes to the owner teams, first-class collection (FR-601): it opens nothing,
/// only the owner team of an API opens it.
/// </summary>
public sealed class ProposedOpenings : IEnumerable<ProposedOpening>
{
    private readonly IReadOnlyList<ProposedOpening> openings;

    private ProposedOpenings(IEnumerable<ProposedOpening> openings)
    {
        this.openings = [.. openings];
    }

    /// <summary>What every company declared without a file starts with.</summary>
    public static ProposedOpenings None { get; } = new([]);

    /// <summary>These openings, as the journal keeps them.</summary>
    public static ProposedOpenings Of(IEnumerable<ProposedOpening> openings) => new(openings);

    /// <summary>What a file that names these APIs proposes among these entries: an API no team owns is proposed to nobody.</summary>
    public static ProposedOpenings Among(CatalogueEntries entries, IReadOnlySet<ApiName> named) =>
        new(entries.Where(entry => named.Contains(entry.Name()) && entry.Owner().Teams.Count > 0).Select(entry => new ProposedOpening(entry.Name(), entry.Owner())));

    /// <summary>Whether the API of this entry is proposed to the team that owns it now.</summary>
    public bool Hold(CatalogueEntry entry) => openings.Any(opening => opening.IsOf(entry));

    /// <summary>The names of the APIs proposed.</summary>
    public IReadOnlySet<ApiName> Names() => openings.Select(opening => opening.Api).ToHashSet();

    public IEnumerator<ProposedOpening> GetEnumerator() => openings.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
