using System.Text;

namespace Foundry.Domain.Catalogue;

/// <summary>What the team wrote in a guide, as it is, and when it last changed; no date when the forge tells none.</summary>
public sealed record GuideText(string Written, DateTimeOffset? ChangedAt)
{
    /// <summary>The first heading of the text, without its marks; none when it has none.</summary>
    internal string? Title() => MarkdownHeadings.FirstOf(Written);

    internal long Size() => Encoding.UTF8.GetByteCount(Written);
}
