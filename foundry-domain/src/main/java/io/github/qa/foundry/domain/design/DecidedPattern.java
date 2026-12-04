package io.github.qa.foundry.domain.design;

/**
 * The pattern a path takes once the decisions apply, and its status (E2.12).
 */
public record DecidedPattern(PathPattern pattern, PatternStatus status) {
}
