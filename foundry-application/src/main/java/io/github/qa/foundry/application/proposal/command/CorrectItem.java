package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person corrects one value of an item of a proposal (E5.1); the
 * item then awaits a decision again.
 */
public record CorrectItem(ProposalId proposalId, TeamSpaceId teamSpaceId, ReviewItemKey key, Reviewer reviewer,
      Correction correction) {
}
