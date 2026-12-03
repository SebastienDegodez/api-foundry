package io.github.qa.foundry.application.traffic.command;

/**
 * Command: receive one OTLP trace export from a Collector, the team token of
 * its {@code x-foundry-token} header designating the team space (E2.1, E2.7).
 */
public record IngestTraces(String token, byte[] payload) {
}
