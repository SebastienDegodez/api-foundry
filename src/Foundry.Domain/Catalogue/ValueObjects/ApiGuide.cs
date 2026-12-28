namespace Foundry.Domain.Catalogue;

/// <summary>
/// A guide a team wrote for its API in its repository, reviewed there (PRD of the portal, §12): neither Microcks nor the traffic
/// verified it.
/// </summary>
public sealed record ApiGuide(GuideFile File, GuideText Text)
{
    /// <summary>Its first heading, else the name of its file.</summary>
    public string Title => Text.Title() ?? File.BareName();
}
