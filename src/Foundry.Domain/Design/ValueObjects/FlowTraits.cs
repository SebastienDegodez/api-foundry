namespace Foundry.Domain.Design;

/// <summary>What tells apart the calls of one service (E2.4): the host they reach and the version that answers, either unknown.</summary>
public sealed record FlowTraits(FlowHost? Host, FlowVersion? Version)
{
    /// <summary>Neither a host nor a version: a service named alone.</summary>
    public static FlowTraits None { get; } = new(null, null);

    /// <summary>These traits, then with each of them left out: what a declaration may ask of a call that carries them.</summary>
    internal IEnumerable<FlowTraits> Subsets() =>
        new[] { this, this with { Version = null }, this with { Host = null }, None }.Distinct();
}
