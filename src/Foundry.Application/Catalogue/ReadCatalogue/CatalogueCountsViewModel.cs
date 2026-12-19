namespace Foundry.Application.Catalogue;

/// <summary>
/// What the catalogue counts under the filters chosen (FR-101, EP-001-S19): the APIs listed and the teams that own them,
/// an API of two teams counting for each, a common API or one of an unknown owner for none; and how many APIs each scope
/// would list under the other filters chosen. Foundry counts: the page counts nothing again.
/// </summary>
public sealed record CatalogueCountsViewModel(int Apis, int Teams, CatalogueScopeCountsViewModel Scopes)
{
    /// <summary>No API: the catalogue before its first pass.</summary>
    public static CatalogueCountsViewModel None { get; } = new(0, 0, new(0, 0, 0));
}

/// <summary>How many APIs « Toutes », « Mes API » and « Communes » would each list under the protocol and the state chosen.</summary>
public sealed record CatalogueScopeCountsViewModel(int All, int Mine, int Common);
