using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the catalogue counts under the filters chosen (FR-101, EP-001-S19): the APIs listed and the teams that own them,
/// an API of two teams counting for each, one without owner or of an unknown owner for none; and how many APIs each scope
/// would list under the other filters chosen. Foundry counts: the page counts nothing again.
/// </summary>
public sealed record CatalogueCountsViewModel(int Apis, int Teams, CatalogueScopeCountsViewModel Scopes)
{
    /// <summary>No API: the catalogue before its first pass.</summary>
    public static CatalogueCountsViewModel None { get; } = new(0, 0, new(0, 0, 0));

    /// <summary>The counts of the APIs listed, and of each scope among the APIs the other filters keep; « Mes API » the APIs of <paramref name="mine"/>.</summary>
    public static CatalogueCountsViewModel Of(CatalogueEntries listed, CatalogueEntries underOtherFilters, CatalogueScope mine) =>
        new(listed.Count(), listed.TeamCount(), new(underOtherFilters.Count(), underOtherFilters.CountIn(mine), underOtherFilters.CountIn(CatalogueScope.Common)));
}

/// <summary>How many APIs « Toutes », « Mes API » and « Sans propriétaire » would each list under the protocol and the state chosen.</summary>
public sealed record CatalogueScopeCountsViewModel(int All, int Mine, int Common);
