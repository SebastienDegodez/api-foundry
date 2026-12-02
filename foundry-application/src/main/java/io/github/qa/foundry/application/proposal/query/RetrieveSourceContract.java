package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the contract a proposal is designed from, when its producer gave it
 * (E5.2): the coverage reads its operations, as the CLI does.
 */
public record RetrieveSourceContract(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
