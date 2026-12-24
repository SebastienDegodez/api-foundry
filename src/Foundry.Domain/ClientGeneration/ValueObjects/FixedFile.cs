namespace Foundry.Domain.ClientGeneration;

/// <summary>A file the proposed fixes change: as it was read, and its text once they are made (FR-505).</summary>
public sealed record FixedFile(SourceFile Read, string Text);
