package io.github.qa.foundry.app.proposal;

/**
 * What the cancellation of an automatic acceptance answers (E4.3): the proposal
 * as it now reads, and the identifier of the withdrawal proposal, null before
 * approval.
 */
public record CancellationView(ProposalView proposal, String withdrawalProposalId) {
}
