package io.github.qa.foundry.domain.proposal;

/**
 * Domain event: a person decided on an item of a proposal. It carries its
 * author, reason and time, being the audit record the decision journal keeps
 * (E1.13, PRD §11 Audit).
 */
public record ProposalItemDecided(DecidedItem item, Ruling ruling) {
}
