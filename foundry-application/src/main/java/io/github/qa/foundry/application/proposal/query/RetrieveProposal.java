package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Query: read a proposal for review (E1.5, E1.10). */
public record RetrieveProposal(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
