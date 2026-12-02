package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: describe the pull request that will carry a proposal, in its team
 * space's language (E1.10, E1.21). The person's own language is not an input.
 */
public record PreparePullRequestDescription(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
