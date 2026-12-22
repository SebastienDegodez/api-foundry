namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the APIs of the catalogue a person may see, in the scope they chose (FR-501): <c>foundry apis --mine</c>,
/// <c>--unowned</c> or <c>--all</c>.
/// </summary>
public sealed record DiscoverApisQuery(CatalogueScopeChoice Scope);
