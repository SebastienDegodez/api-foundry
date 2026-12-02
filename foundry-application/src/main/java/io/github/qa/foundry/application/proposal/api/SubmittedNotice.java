package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * Published record: what the producer of a proposal reports about one operation
 * instead of proposing an item, as a reason the entry point turns into a
 * message ({@code NoDeclaredErrorResponse}, E1.2).
 */
public record SubmittedNotice(OperationKey operation, String reason) {
}
