package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/** An operation whose calls diverge from its contract, and its tally (E2.9). */
public record DivergentOperation(OperationKey operation, OperationTally tally) {
}
