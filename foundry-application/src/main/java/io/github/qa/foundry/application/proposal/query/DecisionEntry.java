package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ArchiveName;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import java.time.Instant;
import java.util.Optional;

/**
 * One decision of the journal: who decided what, why and when, and the delivery
 * that followed once the proposal is approved (E1.13).
 */
public record DecisionEntry(ProposalId proposalId, ReviewItemKey item, Decision decision, DecisionReason reason,
      Reviewer reviewer, Instant decidedAt, Optional<ArchiveName> delivery) {
}
