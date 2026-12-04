package io.github.qa.foundry.domain.teamcontext;

/**
 * A skill or an agent refused (E4.1, AC « skill invalide écarté »): its
 * {@link SkillPlace}, naming the faulty file, and the {@link SkillDefect} that
 * refuses it. A refusal never stops a generation: it goes on without it.
 */
public record SkillRefusal(SkillPlace place, SkillDefect defect) {
}
