package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;

/**
 * Query: the decision journal of a team space, filtered on one proposal when
 * one is given (E1.13, PRD §11 Audit).
 */
public record ListDecisions(TeamSpaceId teamSpaceId, Optional<ProposalId> proposalId) {
   /** The whole journal of the team space. */
   public static ListDecisions of(TeamSpaceId teamSpaceId) {
      return new ListDecisions(teamSpaceId, Optional.empty());
   }

   /** The journal of the team space, filtered on that proposal. */
   public static ListDecisions on(TeamSpaceId teamSpaceId, ProposalId proposalId) {
      return new ListDecisions(teamSpaceId, Optional.of(proposalId));
   }
}
