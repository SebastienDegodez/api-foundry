package io.github.qa.foundry.application.design.api;

/**
 * Published language: how the calls of a journey are correlated (§14 H9): the
 * business header the team chose ({@code x-correlation-id} when blank) and
 * whether the {@code trace_id} stands in when a call carries none.
 */
public record CorrelationView(String header, boolean traceFallback) {
}
