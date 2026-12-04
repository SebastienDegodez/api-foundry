package io.github.qa.foundry.domain.design;

import java.time.Instant;

/** Who decided on a divergence and when (principle 1, §11 Audit). */
public record DivergenceStamp(Decider decider, Instant decidedAt) {
}
