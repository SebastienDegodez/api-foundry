package io.github.qa.foundry.application.proposal.query;

/**
 * Read model of {@link SummarizeOpenProposals}: how many proposals are not
 * approved yet, how many of their items await a decision, and how many values
 * those items trace (E1.8).
 */
public record OpenProposalsSummary(int openProposals, int pendingItems, int values) {
}
