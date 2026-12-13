namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A skill or an agent a team space applies through its AI (E4.1): well formed, as <see cref="TeamSkills"/> accepted it,
/// with where and at which commit it was read. Built only from a reading without defect.
/// </summary>
public sealed class TeamSkill
{
    private readonly SkillSource source;
    private readonly SkillContent content;

    internal TeamSkill(SkillSource source, SkillContent content)
    {
        this.source = source;
        this.content = content;
    }

    public SkillName Name => new(content.Heading.Name!.Trim());

    public string Description => content.Heading.Description!.Trim();

    public string Instructions => content.Instructions;

    public SkillPlace Place => source.Place;

    public SkillVersion Version => source.Version;

    /// <summary>
    /// How a value it produced cites it (E4.1, §11 Audit): <c>&lt;name&gt;@&lt;commit&gt;</c>, the commit's first 7
    /// characters; <c>&lt;name&gt;</c> without a commit.
    /// </summary>
    public string Citation() => Name.Value + (source.Version.Cited() is { } commit ? "@" + commit : "");

    internal int Characters() => content.Characters();
}
