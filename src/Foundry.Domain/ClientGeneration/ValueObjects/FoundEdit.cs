namespace Foundry.Domain.ClientGeneration;

/// <summary>What the guide of a change makes of a call: one edit of its file (FR-505).</summary>
public sealed record FoundEdit(EditedCall Call, CodeEdit Edit);
