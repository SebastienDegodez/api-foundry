package io.github.qa.foundry.domain.proposal;

/**
 * The human decision on a review item (E1.5, E1.13). {@code CORRECTED} is a
 * decision of the journal only (E5.1): a corrected item is pending again.
 */
public enum Decision {
   PENDING, ACCEPTED, REJECTED, CORRECTED
}
