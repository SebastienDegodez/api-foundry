namespace Foundry.Domain.Design;

/// <summary>What was observed of a field: its presence and its types.</summary>
public sealed record FieldObservation(Presence Presence, KindShares Shares);
