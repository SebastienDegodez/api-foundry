namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A file of <c>.foundry/skills/</c> as it was read (E4.1): its <see cref="SkillSource"/> and, when the file could be
/// read, its <see cref="SkillContent"/>. Untrusted: <see cref="Defect"/> names what refuses it.
/// </summary>
public sealed record SkillReading(SkillSource Source, SkillContent? Content)
{
    /// <summary>A file that could not be read: a link, too large, not UTF-8, no front matter.</summary>
    public static SkillReading Unreadable(SkillSource source) => new(source, null);

    /// <summary>The first defect found, in the order of <see cref="SkillDefect"/>; none when it is well formed.</summary>
    public SkillDefect? Defect() => SkillDefect.All.FirstOrDefault(defect => defect.FoundIn(this));

    internal SkillHeading? Heading() => Content?.Heading;

    internal SkillName? Name() => Heading()?.Name is { } name ? SkillName.Named(name.Trim()) : null;

    internal int Characters() => Content?.Characters() ?? 0;

    /// <summary>Its instructions: read only once <see cref="SkillDefect.FileNotReadable"/> found it readable.</summary>
    internal string Instructions() => Content!.Instructions;
}
