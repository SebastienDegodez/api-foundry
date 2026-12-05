namespace Foundry.Domain.Design;

/// <summary>The three levels of the divergence rules (E2.11).</summary>
public enum DivergenceLevel
{
    Error,
    Warning,
    Info,
}

/// <summary>The written form of a <see cref="DivergenceLevel"/>.</summary>
public static class DivergenceLevelExtensions
{
    /// <summary>The level as written: <c>error</c>.</summary>
    public static string Identifier(this DivergenceLevel level) => level.ToString().ToLowerInvariant();
}
