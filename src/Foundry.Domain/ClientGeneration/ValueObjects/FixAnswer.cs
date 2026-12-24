namespace Foundry.Domain.ClientGeneration;

/// <summary>What a touched call gets: the edits of its fix, or why it has none (FR-505).</summary>
public sealed record FixAnswer(CodeEdits Edits, MissingFix Missing)
{
    private static readonly CodeEdits NoEdit = new([]);

    internal static FixAnswer Fixed(CodeEdits edits) => new(edits, MissingFix.None);

    internal static FixAnswer Without(MissingFix missing) => new(NoEdit, missing);
}
