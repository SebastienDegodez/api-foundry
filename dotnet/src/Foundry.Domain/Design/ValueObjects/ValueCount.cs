namespace Foundry.Domain.Design;

/// <summary>One value a divergence names, as JSON, and the calls that gave it (E2.9).</summary>
public sealed record ValueCount(string Value, int Calls);
