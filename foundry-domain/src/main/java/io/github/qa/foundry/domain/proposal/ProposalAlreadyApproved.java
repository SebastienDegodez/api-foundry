package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of a decision on an item of an approved proposal (P-I2): its snapshot
 * is frozen, so no decision can change what it delivers.
 */
public final class ProposalAlreadyApproved extends RuntimeException {
   public ProposalAlreadyApproved() {
      super("ProposalAlreadyApproved");
   }
}
