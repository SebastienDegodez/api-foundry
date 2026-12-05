package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.KeptProposals;
import io.github.qa.foundry.application.proposal.port.ProposalRetention;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;

/**
 * Handles {@link ForgetExpiredProposals}: each team space holding proposals
 * forgets those submitted before its own retention (EP-008-S06 AC-03, H3). The
 * decision journal keeps what was decided on them (§11 Audit).
 */
public final class ForgetExpiredProposalsHandler {
   private static final System.Logger LOG = System.getLogger(ForgetExpiredProposalsHandler.class.getName());
   private final ProposalRetention retention;
   private final KeptProposals proposals;
   private final DecisionClock clock;

   public ForgetExpiredProposalsHandler(ProposalRetention retention, KeptProposals proposals, DecisionClock clock) {
      this.retention = retention;
      this.proposals = proposals;
      this.clock = clock;
   }

   public void handle(ForgetExpiredProposals command) {
      Instant now = clock.now();
      proposals.teamSpaces().forEach(teamSpace -> forget(teamSpace, now));
   }

   /**
    * One team space at a time: one whose retention cannot be read, or whose
    * proposals cannot be forgotten, is logged and kept for the next round, the
    * others are forgotten all the same.
    */
   private void forget(TeamSpaceId teamSpace, Instant now) {
      try {
         proposals.forgetSubmittedBefore(teamSpace, retention.oldestKept(teamSpace, now));
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING, "The expired proposals of {0} were not forgotten: {1}", teamSpace.value(),
               Printable.of(failed.getMessage()));
      }
   }
}
