package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: the team's rule of automatic merge tries again the merge of the pull
 * request of a proposal, while it awaits the forge (E4.3).
 */
public record MergeAutomatically(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
