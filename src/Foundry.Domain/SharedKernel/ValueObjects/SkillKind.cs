namespace Foundry.Domain.SharedKernel;

/// <summary>
/// What a file of <c>.foundry/skills/</c> brings (E4.1): a skill, the file <c>&lt;name&gt;/SKILL.md</c>, or an agent,
/// the file <c>&lt;name&gt;.agent.md</c>. Both bring instructions to the AI, nothing else.
/// </summary>
public enum SkillKind
{
    Skill,
    Agent,
}
