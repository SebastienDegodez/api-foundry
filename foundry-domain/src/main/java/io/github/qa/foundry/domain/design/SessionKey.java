package io.github.qa.foundry.domain.design;

/**
 * The session a call belongs to: what correlates it and the value it shares
 * with the other calls of its session. A header value and a trace id are never
 * the same session.
 */
record SessionKey(CorrelationSource source, String value) {
}
