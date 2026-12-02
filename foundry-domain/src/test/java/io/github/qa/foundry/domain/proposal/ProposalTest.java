package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * P-I3, unique item keys and decisions on items of the proposal: technical
 * guards no scenario of story #23 reaches, since its proposals come from
 * GenerateExamples (branch_unreachable_via_AC).
 */
class ProposalTest {
   private static final ReviewItemKey READ_PASTRY = new ReviewItemKey(new OperationKey("GET /pastry/{name}"),
         "nominal");
   private static final ProposedContent CONTENT = new ProposedContent(
         new ProposalSubject("API Pastry", "2.0", "api-pastry-2.0"), List.of());

   @Test
   void refusesASubmissionWhoseItemsRepeatAKey() {
      DuplicateReviewItem refusal = assertThrows(DuplicateReviewItem.class,
            () -> Proposal.submit(new ProposalId("proposal-1"), new TeamSpaceId("default"), CONTENT,
                  List.of(pending(READ_PASTRY), pending(READ_PASTRY))));

      assertEquals(READ_PASTRY, refusal.item());
   }

   @Test
   void refusesADecisionOnAnItemTheProposalDoesNotHold() {
      Proposal proposal = Proposal.submit(new ProposalId("proposal-1"), new TeamSpaceId("default"), CONTENT,
            List.of(pending(READ_PASTRY)));
      ReviewItemKey unknown = new ReviewItemKey(new OperationKey("GET /pastry"), "nominal");

      ReviewItemNotFound refusal = assertThrows(ReviewItemNotFound.class, () -> proposal.accept(unknown));

      assertEquals(unknown, refusal.item());
      assertEquals(1, proposal.pendingCount());
   }

   @Test
   void recordsTheAcceptanceOfAnItem() {
      ReviewItemKey listPastries = new ReviewItemKey(new OperationKey("GET /pastry"), "nominal");
      Proposal proposal = Proposal.submit(new ProposalId("proposal-1"), new TeamSpaceId("default"), CONTENT,
            List.of(pending(READ_PASTRY), pending(listPastries)));

      proposal.accept(READ_PASTRY);

      assertEquals(List.of(Decision.ACCEPTED, Decision.PENDING), proposal.items().map(ReviewItem::decision).toList());
   }

   private static ReviewItem pending(ReviewItemKey key) {
      return ReviewItem.pending(key, new Provenance("nominal"));
   }
}
