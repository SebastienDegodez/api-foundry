package io.github.qa.foundry.application.traffic.command;

/**
 * Command: keep the oldest export of the queue as the traffic of its team space
 * (E2.1, E2.2, E2.7, §11 Scalabilité); the receiver sends it once per export it
 * queued.
 */
public record KeepQueuedTraces() {
}
