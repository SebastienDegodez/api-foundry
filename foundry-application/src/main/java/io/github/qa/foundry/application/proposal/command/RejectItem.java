package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Command: a person rejects one item of a proposal, with a reason (E1.13). */
public record RejectItem(ProposalId proposalId, TeamSpaceId teamSpaceId, ReviewItemKey key, Reviewer reviewer,
      DecisionReason reason) {
}
