package io.github.qa.foundry.domain.proposal;

/** The object of a decision: an item of a proposal (E1.13). */
public record DecidedItem(ProposalId proposalId, ReviewItemKey key) {
}
