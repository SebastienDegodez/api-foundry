package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: the explicit rule of the team accepts, without a person, the items
 * of a proposal just submitted that reach its threshold (E4.3, E1.13).
 */
public record AcceptAutomatically(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
