package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * What the design reports about an operation instead of inventing an example
 * (E1.2): a reason, turned into a message by the entry point.
 */
public record DesignNotice(OperationKey operation, DesignNoticeReason reason) {
}
