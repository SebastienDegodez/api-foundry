namespace Foundry.Domain.Contract;

/// <summary>One fact a consumer of a contract relies on (E1.14): at a place, a facet.</summary>
public sealed record ShapeFact(FactPlace Place, Facet Facet);
