package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Who a proposal is: its identifier within its team space (P-I4).
 */
record ProposalIdentity(ProposalId id, TeamSpaceId teamSpaceId) {

   /** Whether this proposal is one of that team space. */
   boolean belongsTo(TeamSpaceId other) {
      return teamSpaceId.equals(other);
   }
}
