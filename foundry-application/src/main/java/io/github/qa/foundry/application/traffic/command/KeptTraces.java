package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.application.traffic.port.QueuedTraces;

/**
 * The export taken out of the queue and kept, and what it gave (E2.1, E2.7).
 */
public record KeptTraces(QueuedTraces traces, ReceptionReport report) {
}
