package io.github.qa.foundry.domain.traffic;

/**
 * The kind of a span, as OpenTelemetry names it: only a {@code SERVER} span can
 * describe an HTTP call the observed service answered (E2.7).
 */
public enum SpanKind {
   UNSPECIFIED, INTERNAL, SERVER, CLIENT, PRODUCER, CONSUMER
}
