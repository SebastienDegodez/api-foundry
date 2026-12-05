package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.ConfidenceThresholds;
import io.github.qa.foundry.application.proposal.port.ReviewThreshold;
import io.github.qa.foundry.domain.proposal.OriginKind;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Handles {@link SummarizeOpenProposals}: reads every proposal of the team
 * space, never another's (P-I4), and counts what the ones not yet approved
 * still wait for, and how many of their values an AI set.
 */
public final class SummarizeOpenProposalsHandler {
   private final ProposalRepository proposals;
   private final ConfidenceThresholds thresholds;

   public SummarizeOpenProposalsHandler(ProposalRepository proposals, ConfidenceThresholds thresholds) {
      this.proposals = proposals;
      this.thresholds = thresholds;
   }

   /** A handler that holds the scores against the default threshold, 0.80. */
   public SummarizeOpenProposalsHandler(ProposalRepository proposals) {
      this(proposals, ConfidenceThresholds.UNSET);
   }

   public OpenProposalsSummary handle(SummarizeOpenProposals query) {
      List<ProposalReview> open = reviewsIn(query.teamSpaceId()).stream().filter(review -> !review.approved()).toList();
      int pending = open.stream().mapToInt(ProposalReview::pendingCount).sum();
      List<ValueProvenance> values = open.stream().flatMap(review -> review.items().stream())
            .flatMap(item -> item.values().stream()).toList();
      int aiValues = (int) values.stream().filter(value -> OriginKind.of(value.origin()).byAi()).count();
      return new OpenProposalsSummary(open.size(), pending, values.size(), aiValues);
   }

   private List<ProposalReview> reviewsIn(TeamSpaceId teamSpaceId) {
      ReviewThreshold threshold = thresholds.of(teamSpaceId);
      return proposals.allIn(teamSpaceId).stream().map(proposal -> {
         ProposalReviewBuilder review = new ProposalReviewBuilder(threshold);
         proposal.describeTo(review);
         return review.build();
      }).toList();
   }
}
