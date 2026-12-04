package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What the step patterns made of a step: the step matched by the first pattern
 * that matches it whole, if any, and how many matches were abandoned on the way
 * because they read past their budget.
 */
public record PatternMatch(Optional<MatchedStep> step, int abandoned) {
}
