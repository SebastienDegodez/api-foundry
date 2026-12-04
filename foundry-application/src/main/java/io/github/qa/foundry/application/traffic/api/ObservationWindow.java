package io.github.qa.foundry.application.traffic.api;

/**
 * Published language: the days the traffic of a team space is kept, hence the
 * window of what it observed (E2.18, §11 Données).
 */
public record ObservationWindow(long days) {
}
