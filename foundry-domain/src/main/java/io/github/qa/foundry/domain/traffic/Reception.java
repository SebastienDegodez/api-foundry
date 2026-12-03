package io.github.qa.foundry.domain.traffic;

/**
 * The report of one OTLP export: the exchanges it gave and the spans it ignored
 * (E2.7).
 */
public record Reception(Exchanges exchanges, IgnoredSpans ignored) {
}
