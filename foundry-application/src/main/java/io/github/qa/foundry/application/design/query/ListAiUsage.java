package io.github.qa.foundry.application.design.query;

import java.time.Instant;

/**
 * Query of the administrator: the AI calls of every team space since this time
 * (§11 Audit).
 */
public record ListAiUsage(Instant since) {
}
