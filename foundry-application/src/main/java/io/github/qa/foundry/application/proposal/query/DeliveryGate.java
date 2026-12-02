package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ApprovedSnapshot;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * What decides what may leave Foundry (E1.10, E1.13): the examples of rejected
 * items taken out, the pull request text written, the checks run. The preview,
 * the published verdict, the approval and a pipeline's export read the same
 * candidate through it, and the approval freezes exactly what the checks read
 * (P-I5).
 */
public final class DeliveryGate {
   private final RejectionFilter rejectionFilter;
   private final PullRequestDescriptions descriptions;
   private final DeliveryChecks checks;

   public DeliveryGate(RejectionFilter rejectionFilter, PullRequestDescriptions descriptions, DeliveryChecks checks) {
      this.rejectionFilter = rejectionFilter;
      this.descriptions = descriptions;
      this.checks = checks;
   }

   /** What would leave now: the files and the pull request text. */
   public DeliveryCandidate candidate(Proposal proposal, TeamSpaceId teamSpace) {
      return proposal.deliveryCandidate(rejectionFilter, descriptions.writer(teamSpace));
   }

   /** The report of the checks on what would leave now. */
   public CheckReport check(Proposal proposal, TeamSpaceId teamSpace) {
      return checks.check(candidate(proposal, teamSpace));
   }

   /**
    * What a pipeline generation lets out: the content of the candidate, once the
    * checks found no failure in it (P-I5); nothing is frozen (E1.6).
    */
   public DeliveryContent export(Proposal proposal, TeamSpaceId teamSpace) {
      return candidate(proposal, teamSpace).checkedWith(checks);
   }

   /** Approves: the checks run on what would leave, and exactly that is frozen. */
   public void approve(Proposal proposal, TeamSpaceId teamSpace) {
      proposal.approve(rejectionFilter, descriptions.writer(teamSpace), checks);
   }

   /**
    * The snapshot a pull request leaves from: approves first, as {@link #approve}
    * does, only when nobody approved yet (P-I7).
    */
   public ApprovedSnapshot approvedForDelivery(Proposal proposal, TeamSpaceId teamSpace) {
      return proposal.approvedForDelivery(rejectionFilter, descriptions.writer(teamSpace), checks);
   }
}
