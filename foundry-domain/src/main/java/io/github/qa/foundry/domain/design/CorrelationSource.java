package io.github.qa.foundry.domain.design;

/**
 * What correlates a session (§14 H9): the business header, or the trace id
 * alone, which covers one call and its sub-calls, never a whole journey.
 */
public enum CorrelationSource {
   HEADER, TRACE
}
