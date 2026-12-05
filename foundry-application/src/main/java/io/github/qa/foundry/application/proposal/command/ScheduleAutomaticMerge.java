package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: Foundry opened this pull request for a proposal of a team space; the
 * team's rule of automatic merge takes it when the proposal qualifies (E4.3).
 */
public record ScheduleAutomaticMerge(ProposalId proposalId, TeamSpaceId teamSpaceId, PullRequestLocation pullRequest) {
}
