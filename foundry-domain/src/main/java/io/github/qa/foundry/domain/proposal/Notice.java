package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * What the producer of a proposal reports about one operation instead of
 * proposing an item ({@code NoDeclaredErrorResponse}, E1.2): it awaits no
 * decision and is not delivered. The reason is turned into a message by the
 * entry point.
 */
public record Notice(OperationKey operation, String reason) {
}
