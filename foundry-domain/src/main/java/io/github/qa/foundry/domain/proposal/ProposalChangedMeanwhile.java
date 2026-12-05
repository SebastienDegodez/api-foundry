package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of a save: the proposal was changed, approved or forgotten by another
 * request since it was loaded (EP-008-S06, PRD §11 Scalability). Nothing of
 * this change is kept; loading the proposal again shows what it is now.
 */
public final class ProposalChangedMeanwhile extends RuntimeException {
   public ProposalChangedMeanwhile() {
      super("ProposalChangedMeanwhile");
   }
}
