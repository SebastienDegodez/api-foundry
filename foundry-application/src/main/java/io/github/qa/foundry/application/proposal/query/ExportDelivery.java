package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the files a proposal would let out, once the checks of E1.10 found no
 * failure in them, for a pipeline generation (E1.6).
 */
public record ExportDelivery(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
