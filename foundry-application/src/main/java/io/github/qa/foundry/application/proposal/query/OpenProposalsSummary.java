package io.github.qa.foundry.application.proposal.query;

/**
 * Read model of {@link SummarizeOpenProposals}: how many proposals are not
 * approved yet, how many of their items await a decision, how many values those
 * items trace (E1.8) and how many of them an AI set (E4.4; PRD §19, Vue
 * d'ensemble, zone 5).
 */
public record OpenProposalsSummary(int openProposals, int pendingItems, int values, int aiValues) {
}
