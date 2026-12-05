package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.command.ForgetExpiredProposalsHandler;
import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.KeptProposals;
import io.github.qa.foundry.application.proposal.port.ProposalRetention;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;

/**
 * Composition root of the retention of proposals (EP-008-S06 AC-03, PRD §11
 * Données, H3): a team space keeps its proposals as long as its traffic, the
 * {@code traffic.retentionDays} of its {@code .foundry/config.yaml}, 7 days by
 * default, since a proposal holds values read from that traffic.
 */
@Singleton
public class ProposalRetentionWiring {
   @Produces
   @Singleton
   ProposalRetention proposalRetention(TeamTrafficSettings settings) {
      return (teamSpaceId, now) -> settings.settingsOf(teamSpaceId).retention().oldestKept(now);
   }

   @Produces
   @Singleton
   ForgetExpiredProposalsHandler forgetExpiredProposals(ProposalRetention retention, KeptProposals proposals,
         DecisionClock clock) {
      return new ForgetExpiredProposalsHandler(retention, proposals, clock);
   }
}
