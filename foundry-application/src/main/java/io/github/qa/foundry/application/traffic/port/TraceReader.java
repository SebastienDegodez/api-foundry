package io.github.qa.foundry.application.traffic.port;

import io.github.qa.foundry.domain.traffic.Span;
import java.io.InputStream;
import java.util.List;

/**
 * Reads the spans of one OTLP export (Anti-Corruption Layer over the
 * OpenTelemetry protocol, E2.1): their kind and attributes, nothing of the
 * protocol's own types, the same spans whatever its encoding. Refuses a payload
 * it cannot read in that encoding with {@link TracesNotReadable}, one holding
 * more than its bytes allow with {@link TracesTooLarge}.
 */
public interface TraceReader {
   /**
    * The spans of the export this stream holds in this encoding, read as it comes:
    * the caller bounds the stream (E2.1).
    */
   List<Span> spans(TraceEncoding encoding, InputStream payload);
}
