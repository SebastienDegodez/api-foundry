using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The scope of the catalogue a person chooses (FR-101): every API (« Toutes »), the APIs of their teams (« Mes API »:
/// an owner that names at least one of them, never one without owner nor an unknown one), or the APIs without owner
/// (« Sans propriétaire »: no team owns them, never an unknown owner, A4.2).
/// </summary>
public sealed class CatalogueScope
{
    private readonly Func<ApiOwner, bool> keeps;

    private CatalogueScope(Func<ApiOwner, bool> keeps)
    {
        this.keeps = keeps;
    }

    /// <summary>« Toutes »: every API of the catalogue, whoever owns it.</summary>
    public static CatalogueScope All { get; } = new(_ => true);

    /// <summary>« Sans propriétaire »: the APIs no team owns.</summary>
    public static CatalogueScope Common { get; } = new(owner => owner.IsCommon());

    /// <summary>« Mes API »: the APIs of these teams of the person; none when the person has no team.</summary>
    public static CatalogueScope Mine(IEnumerable<TeamSpaceId> teams)
    {
        IReadOnlyList<TeamSpaceId> mine = [.. teams];
        return new(owner => owner.Teams.Any(mine.Contains));
    }

    /// <summary>Whether an API of this owner is in the scope.</summary>
    internal bool Keeps(ApiOwner owner) => keeps(owner);
}
