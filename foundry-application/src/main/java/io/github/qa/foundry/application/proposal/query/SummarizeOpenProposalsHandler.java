package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.ConfidenceThresholds;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Handles {@link SummarizeOpenProposals}: reads every proposal of the team
 * space, never another's (P-I4), and counts what the ones not yet approved
 * still wait for.
 */
public final class SummarizeOpenProposalsHandler {
   private final ProposalRepository proposals;

   public SummarizeOpenProposalsHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public OpenProposalsSummary handle(SummarizeOpenProposals query) {
      List<ProposalReview> open = reviewsIn(query.teamSpaceId()).stream().filter(review -> !review.approved()).toList();
      int pending = open.stream().mapToInt(ProposalReview::pendingCount).sum();
      int values = open.stream().flatMap(review -> review.items().stream()).mapToInt(item -> item.values().size())
            .sum();
      return new OpenProposalsSummary(open.size(), pending, values);
   }

   private List<ProposalReview> reviewsIn(TeamSpaceId teamSpaceId) {
      return proposals.allIn(teamSpaceId).stream().map(proposal -> {
         ProposalReviewBuilder review = new ProposalReviewBuilder(ConfidenceThresholds.UNSET.of(teamSpaceId));
         proposal.describeTo(review);
         return review.build();
      }).toList();
   }
}
