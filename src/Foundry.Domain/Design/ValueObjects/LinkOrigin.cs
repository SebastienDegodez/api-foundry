namespace Foundry.Domain.Design;

/// <summary>
/// How a scenario is linked to its operation, from the strongest to the weakest (PRD §14, E1.3): its <c>@operation</c>
/// tag, a scenario reference of <c>.foundry/mappings.yaml</c>, a reusable step pattern.
/// </summary>
public enum LinkOrigin
{
    Tag,
    Reference,
    Pattern,
}

/// <summary>The written form of a <see cref="LinkOrigin"/>.</summary>
public static class LinkOriginExtensions
{
    /// <summary>The origin as written: <c>reference</c>.</summary>
    public static string Text(this LinkOrigin origin) => origin.ToString().ToLowerInvariant();
}
