package io.github.qa.foundry.domain.teamcontext;

/**
 * Where a skill or an agent was read and at which version (E4.1): its
 * {@link SkillPlace} and the {@link SkillVersion} of its folder.
 */
public record SkillSource(SkillPlace place, SkillVersion version) {
}
