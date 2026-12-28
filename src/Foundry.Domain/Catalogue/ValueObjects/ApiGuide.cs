namespace Foundry.Domain.Catalogue;

/// <summary>
/// A guide a team wrote for its API in its repository, reviewed there (PRD of the portal, §12): neither Microcks nor the traffic
/// verified it.
/// </summary>
public sealed record ApiGuide(GuideFile File, GuideText Text)
{
    /// <summary>The most characters of a title: a longer heading is a line of the text, that a list never repeats whole.</summary>
    public const int LongestTitle = 200;

    /// <summary>Its first heading, else the name of its file, cut after <see cref="LongestTitle"/> characters.</summary>
    public string Title => (Text.Title() ?? File.BareName()).CutAfter(LongestTitle);
}
