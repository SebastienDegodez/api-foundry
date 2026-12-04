package io.github.qa.foundry.domain.proposal;

import java.util.Optional;

/**
 * What the cancellation of an automatic acceptance leaves (E4.3, PRD §11
 * Audit): the decision the journal keeps and, when the proposal was already
 * approved, the withdrawal proposal a person delivers to take the example back
 * out.
 */
public record CancelledAcceptance(ProposalItemDecided decided, Optional<Proposal> withdrawal) {
}
