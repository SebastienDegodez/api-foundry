namespace Foundry.Domain.Catalogue;

/// <summary>
/// A guide a team wrote for its API in its repository, reviewed there (PRD of the portal, §12): neither Microcks nor the traffic
/// verified it.
/// </summary>
public sealed record ApiGuide(RepositoryFile File, RepositoryText Text)
{
    /// <summary>The most characters of a title: a longer heading is a line of the text, that a list never repeats whole.</summary>
    public const int LongestTitle = 200;

    private const string Extension = ".md";

    /// <summary>Its first heading, else the name of its file, cut after <see cref="LongestTitle"/> characters.</summary>
    public string Title => (MarkdownHeadings.FirstOf(Text.Written) ?? File.Name[..^Extension.Length]).CutAfter(LongestTitle);

    /// <summary>Whether this file is written in Markdown, the one form of a guide.</summary>
    internal static bool IsIn(RepositoryFile file) => file.Name.Length > Extension.Length && file.Name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);
}
