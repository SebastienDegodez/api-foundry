package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person rewrites the title and body of a proposal's pull request
 * before approval (E1.10).
 */
public record EditPullRequestDescription(ProposalId proposalId, TeamSpaceId teamSpaceId, String title, String body) {
}
