package io.github.qa.foundry.domain.traffic;

/**
 * How many spans of a reception were not HTTP server spans, ignored and counted
 * in the reception report (E2.7).
 */
public record IgnoredSpans(int count) {
}
