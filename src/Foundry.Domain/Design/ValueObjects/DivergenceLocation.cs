namespace Foundry.Domain.Design;

/// <summary>
/// Where a divergence sits in a call (E2.9): a body, a query or path parameter, a response header, or the status itself.
/// </summary>
public enum DivergenceLocation
{
    Body,
    Query,
    Path,
    Header,
    Status,
}

/// <summary>The written form of a <see cref="DivergenceLocation"/>.</summary>
public static class DivergenceLocationExtensions
{
    /// <summary>The location as written: <c>header</c>.</summary>
    public static string Identifier(this DivergenceLocation location) => location.ToString().ToLowerInvariant();
}
