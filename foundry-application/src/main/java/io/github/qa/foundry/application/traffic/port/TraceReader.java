package io.github.qa.foundry.application.traffic.port;

import io.github.qa.foundry.domain.traffic.Span;
import java.util.List;

/**
 * Reads the spans of one OTLP export (Anti-Corruption Layer over the
 * OpenTelemetry protocol, E2.1): their kind and attributes, nothing of the
 * protocol's own types. Refuses a payload it cannot read with
 * {@link TracesNotReadable}.
 */
public interface TraceReader {
   List<Span> spans(byte[] payload);
}
