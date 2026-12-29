using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What a search of the catalogue found (FR-106, Q2): the results shown, 50 at most, and how many it found in all.</summary>
public sealed record SearchAnswer(ValueList<SearchHit> Shown, int Total)
{
    /// <summary>The most results a search shows.</summary>
    public const int MostShown = 50;

    /// <summary>The most skills of one API a search shows: a long card never hides the other results.</summary>
    public const int MostSkillsOfAnApi = 3;

    /// <summary>Nothing found.</summary>
    public static SearchAnswer None { get; } = new([], 0);
}
