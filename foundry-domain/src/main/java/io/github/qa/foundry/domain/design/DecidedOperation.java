package io.github.qa.foundry.domain.design;

/**
 * An operation the calls used: their method and the pattern of their path, and
 * where that pattern stands (E2.12).
 */
public record DecidedOperation(TrafficOperation operation, PatternStatus status) {
}
