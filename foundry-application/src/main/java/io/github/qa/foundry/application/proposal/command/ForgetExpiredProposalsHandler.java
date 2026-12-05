package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.KeptProposals;
import io.github.qa.foundry.application.proposal.port.ProposalRetention;
import java.time.Instant;

/**
 * Handles {@link ForgetExpiredProposals}: each team space holding proposals
 * forgets those submitted before its own retention (EP-008-S06 AC-03, H3). The
 * decision journal keeps what was decided on them (§11 Audit).
 */
public final class ForgetExpiredProposalsHandler {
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
      proposals.teamSpaces()
            .forEach(teamSpace -> proposals.forgetSubmittedBefore(teamSpace, retention.oldestKept(teamSpace, now)));
   }
}
