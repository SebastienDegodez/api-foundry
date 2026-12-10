namespace Foundry.Domain.Proposal;

/// <summary>Where a field is: its place (<c>request</c>, <c>response 202</c>) and its path (<c>settlement.iban</c>).</summary>
public sealed record FieldPlacement(BodyPlace Place, BodyPath Path);
