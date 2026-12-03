package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.application.traffic.port.TraceEncoding;
import java.io.InputStream;

/**
 * Command: receive one OTLP trace export from a Collector, the team token of
 * its {@code x-foundry-token} header designating the team space (E2.1, E2.7),
 * its payload, in its encoding, a stream the receiver bounds.
 */
public record IngestTraces(String token, TraceEncoding encoding, InputStream payload) {
}
