package io.github.qa.foundry.domain.design;

/**
 * Domain event: a person confirmed or corrected a path pattern; appended to the
 * team space's path decisions journal (E2.12, §11 Audit).
 */
public record PathPatternDecided(PathDecision decision, PathDecisionStamp stamp) {
}
