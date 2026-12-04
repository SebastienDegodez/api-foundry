package io.github.qa.foundry.domain.teamcontext;

/**
 * What a file of {@code .foundry/skills/} brings (E4.1): a skill, the file
 * {@code <name>/SKILL.md}, or an agent, the file {@code <name>.agent.md}. Both
 * bring instructions to the AI, nothing else.
 */
public enum SkillKind {
   SKILL, AGENT
}
