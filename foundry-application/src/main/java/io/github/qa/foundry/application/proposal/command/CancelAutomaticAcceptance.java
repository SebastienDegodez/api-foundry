package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person cancels the automatic acceptance of one item (E4.3, PRD §11
 * Audit); the entry point gives the identifier of the withdrawal proposal, used
 * only when the proposal was already approved.
 */
public record CancelAutomaticAcceptance(ProposalId proposalId, TeamSpaceId teamSpaceId, ReviewItemKey key,
      Reviewer reviewer, ProposalId withdrawalId) {
}
