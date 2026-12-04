package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: whether the team space allows the automatic merge of its pull
 * requests, and where the one of this proposal stands (E4.3).
 */
public record RetrieveAutomaticMerge(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
