package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: preview what approving a proposal would let out of Foundry, and why
 * (E1.10).
 */
public record PreviewDelivery(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
