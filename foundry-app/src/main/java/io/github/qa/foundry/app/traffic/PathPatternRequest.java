package io.github.qa.foundry.app.traffic;

/**
 * A decision on a path pattern: the pattern as listed and, for a correction,
 * the pattern it should be (E2.12).
 */
public record PathPatternRequest(String pattern, String corrected) {
}
