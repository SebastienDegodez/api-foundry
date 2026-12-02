package io.github.qa.foundry.domain.proposal;

import java.time.Instant;

/**
 * Who decided and when (E1.13, PRD §11 Audit): the time comes from the caller,
 * never from a clock of the domain.
 */
public record DecisionStamp(Reviewer reviewer, Instant decidedAt) {
}
