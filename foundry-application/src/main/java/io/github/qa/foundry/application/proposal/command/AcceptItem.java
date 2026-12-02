package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Command: a person accepts one item of a proposal (E1.5, E1.13). */
public record AcceptItem(ProposalId proposalId, TeamSpaceId teamSpaceId, ReviewItemKey key, Reviewer reviewer) {
}
