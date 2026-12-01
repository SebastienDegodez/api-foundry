package io.github.qa.foundry.domain.proposal;

/**
 * No proposal has this identifier in this team space (P-I4); a proposal of
 * another team space is indistinguishable from an absent one.
 */
public final class ProposalNotFound extends RuntimeException {
   private final ProposalId proposalId;

   public ProposalNotFound(ProposalId proposalId) {
      super("ProposalNotFound");
      this.proposalId = proposalId;
   }

   public ProposalId proposalId() {
      return proposalId;
   }
}
