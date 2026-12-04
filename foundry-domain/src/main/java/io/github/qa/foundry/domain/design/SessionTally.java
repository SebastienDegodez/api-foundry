package io.github.qa.foundry.domain.design;

/**
 * How many sessions follow a sequence, and what correlates them: the header
 * when one of them carries it, else the trace id alone.
 */
public record SessionTally(int sessions, CorrelationSource correlation) {
}
