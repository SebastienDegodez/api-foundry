package io.github.qa.foundry.domain.design;

import java.time.Instant;

/** Who took a path decision and when (E2.12, §11 Audit). */
public record PathDecisionStamp(Decider decider, Instant decidedAt) {
}
