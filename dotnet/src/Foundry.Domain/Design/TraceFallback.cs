namespace Foundry.Domain.Design;

/// <summary>Whether the trace id correlates a call that carries no correlation header (§14 H9).</summary>
public enum TraceFallback
{
    On,
    Off,
}

/// <summary>How a <see cref="TraceFallback"/> is made.</summary>
public static class TraceFallbackExtensions
{
    /// <summary>The fallback that is on when <paramref name="on"/> is.</summary>
    public static TraceFallback Of(bool on) => on ? TraceFallback.On : TraceFallback.Off;
}
