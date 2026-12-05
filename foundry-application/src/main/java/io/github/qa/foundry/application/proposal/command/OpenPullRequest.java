package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person opens the pull request of a proposal onto a base branch of
 * a repository (E1.5); the journal names that person (E1.13).
 */
public record OpenPullRequest(ProposalId proposalId, TeamSpaceId teamSpaceId, RepositoryBranch base,
      Reviewer openedBy) {
}
