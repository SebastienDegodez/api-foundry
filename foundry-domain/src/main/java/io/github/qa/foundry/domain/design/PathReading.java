package io.github.qa.foundry.domain.design;

import java.util.function.Function;

/**
 * How a measure reads the paths of a team space: the decisions of its people, a
 * path kept fixed matching only an exact template (E2.12), and the pattern each
 * path takes in the Sources screen (E2.8).
 */
public record PathReading(PathDecisions decisions, Function<ObservedPath, DecidedPattern> patterns) {
}
