using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The scope of the catalogue a person chooses (FR-101): every API, the APIs of their teams (« Mes API »), or the common
/// APIs (« Communes »).
/// </summary>
public sealed class CatalogueScope
{
    private CatalogueScope(IEnumerable<TeamSpaceId> teams)
    {
        Teams = [.. teams];
    }

    /// <summary>« Toutes »: every API of the catalogue.</summary>
    public static CatalogueScope All { get; } = new([]);

    /// <summary>« Communes »: the APIs no team owns.</summary>
    public static CatalogueScope Common { get; } = new([]);

    /// <summary>The teams of the person, for « Mes API ».</summary>
    public IReadOnlyList<TeamSpaceId> Teams { get; }

    /// <summary>« Mes API »: the APIs of these teams of the person.</summary>
    public static CatalogueScope Mine(IEnumerable<TeamSpaceId> teams) => new(teams);
}
