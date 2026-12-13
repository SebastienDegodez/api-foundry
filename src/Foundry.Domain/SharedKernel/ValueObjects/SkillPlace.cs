namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Where a skill or an agent is (E4.1): its <see cref="SkillScope"/> and its file, as the repository names it
/// (<c>.foundry/skills/payments-iban-rules/SKILL.md</c>, <c>.foundry/skills/reviewer.agent.md</c>). Its kind and the name
/// it must carry come from its file.
/// </summary>
public sealed record SkillPlace(SkillScope Scope, string File)
{
    private const string SkillFile = "/SKILL.md";
    private const string AgentSuffix = ".agent.md";
    private const char Slash = '/';

    /// <summary>A skill when its file is <c>&lt;name&gt;/SKILL.md</c>, an agent otherwise.</summary>
    public SkillKind Kind() => File.EndsWith(SkillFile, StringComparison.Ordinal) ? SkillKind.Skill : SkillKind.Agent;

    /// <summary>The name its file gives: its folder for a skill, its file without <c>.agent.md</c> for an agent.</summary>
    public string? NameOfItsFile() => Kind() == SkillKind.Skill ? FolderName() : AgentName();

    private string FolderName()
    {
        var folder = File[..^SkillFile.Length];
        return folder[(folder.LastIndexOf(Slash) + 1)..];
    }

    private string? AgentName()
    {
        var name = File[(File.LastIndexOf(Slash) + 1)..];
        return name.EndsWith(AgentSuffix, StringComparison.Ordinal) ? name[..^AgentSuffix.Length] : null;
    }
}
