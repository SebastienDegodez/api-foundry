namespace Foundry.Domain.Proposal;

/// <summary>The path of a field in its body, its names joined by dots (<c>settlement.iban</c>), never its value (NFR-02).</summary>
public sealed record BodyPath(string Value);
