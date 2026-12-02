package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * Identifies a review item within a proposal: its operation and its item name
 * (P-I3).
 */
public record ReviewItemKey(OperationKey operation, ItemName itemName) {
}
