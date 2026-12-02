package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Command: a person approves a whole proposal (E1.5). */
public record ApproveProposal(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
