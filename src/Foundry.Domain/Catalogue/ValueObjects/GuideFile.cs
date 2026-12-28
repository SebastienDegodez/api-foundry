namespace Foundry.Domain.Catalogue;

/// <summary>A file of the folder of the guides of an API (PRD of the portal, §12): its name, which orders it, and its content as the forge identifies it.</summary>
public sealed record GuideFile(string Name, GuideContent Content)
{
    private const string Extension = ".md";

    /// <summary>Its name without its extension: its title when its text has none.</summary>
    internal string BareName() => Name[..^Extension.Length];

    /// <summary>Whether it is written in Markdown, the one form of a guide.</summary>
    internal bool IsMarkdown() => Name.Length > Extension.Length && Name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);
}
