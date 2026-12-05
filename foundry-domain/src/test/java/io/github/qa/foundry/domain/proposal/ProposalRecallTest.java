package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * A proposal a store kept comes back the same (EP-008-S06, PRD §11
 * Scalability): its delivery, text, approval, items with their decisions, notes
 * and notices, and it keeps guarding its invariants.
 */
class ProposalRecallTest {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-1");
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("payments-team");
   private static final ReviewItemKey READ_PASTRY = key("GET /pastry/{name}");
   private static final ReviewItemKey LIST_PASTRIES = key("GET /pastry");
   private static final ProposedContent CONTENT = new ProposedContent(
         new ProposalSubject(ApiIdentity.of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
         new ProposedFiles(List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples"))),
         new CoverageReport(List.of()));
   private static final DeliveryChecks ALL_PASSED = candidate -> candidate.report(List.of(
         CheckResult.passed(DeliveryCheck.OPENAPI_VALID), CheckResult.passed(DeliveryCheck.API_EXAMPLES_VALID),
         CheckResult.passed(DeliveryCheck.OPERATION_KEYS_CONFORM), CheckResult.passed(DeliveryCheck.ARAZZO_VALID)));
   private static final PullRequestWriter WRITER = proposal -> new PullRequestText("generated", "body");
   private static final RejectionFilter KEEP_FILES = (files, rejected) -> files;
   private static final Ruling BY_CLAIRE = new Ruling(Verdict.accepted(),
         new DecisionStamp(new Reviewer("Claire"), Instant.parse("2026-11-16T10:42:00Z")));

   @Test
   void anApprovedProposalComesBackWithItsSnapshotAndRefusesNewDecisions() {
      Proposal proposal = submitted();
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      proposal.decide(LIST_PASTRIES, BY_CLAIRE);
      proposal.editPullRequestDescription(new PullRequestText("foundry: examples", "reviewed"));
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);

      Proposal recalled = recalled(proposal);

      assertEquals(recordOf(proposal), recordOf(recalled));
      assertEquals(proposal.approvedSnapshot(), recalled.approvedSnapshot());
      assertThrows(ProposalAlreadyApproved.class, () -> recalled.decide(READ_PASTRY, BY_CLAIRE));
   }

   @Test
   void aProposalUnderReviewComesBackWithItsDecisionsAndCanStillBeDecided() {
      Proposal proposal = submitted();
      proposal.decide(READ_PASTRY, BY_CLAIRE);

      Proposal recalled = recalled(proposal);

      assertEquals(recordOf(proposal), recordOf(recalled));
      assertEquals(1, recalled.pendingCount());
      recalled.decide(LIST_PASTRIES, BY_CLAIRE);
      assertEquals(0, recalled.pendingCount());
      assertEquals(1, proposal.pendingCount());
   }

   @Test
   void aRecallWithoutIdentityOrDeliveryIsRefused() {
      ProposalRecall withoutIdentity = new ProposalRecall();
      withoutIdentity.delivery(new ProposedDelivery(CONTENT, Optional.empty()));
      ProposalRecall withoutDelivery = new ProposalRecall();
      withoutDelivery.identity(PROPOSAL, TEAM_SPACE);

      assertThrows(IllegalStateException.class, withoutIdentity::proposal);
      assertThrows(IllegalStateException.class, withoutDelivery::proposal);
   }

   private static Proposal submitted() {
      return Proposal.submit(PROPOSAL, TEAM_SPACE,
            new ProposedDelivery(CONTENT, Optional.of(new SourceContract("api-pastry-2.0.yaml", "openapi: 3.0.3"))),
            List.of(ReviewItem.pending(READ_PASTRY, new Provenance("nominal")),
                  ReviewItem.pending(LIST_PASTRIES, new Provenance("nominal"), Severity.BREAKING)),
            List.of(new Notice(new OperationKey("DELETE /pastry/{name}"), "NoExample")),
            List.of(new ProposalNote("ContractUnreadable", List.of("api-pastry-2.0.yaml"))));
   }

   private static Proposal recalled(Proposal proposal) {
      ProposalRecall recall = new ProposalRecall();
      proposal.recordTo(recall);
      return recall.proposal();
   }

   private static List<Object> recordOf(Proposal proposal) {
      Recorded recorded = new Recorded();
      proposal.recordTo(recorded);
      return recorded.told;
   }

   private static ReviewItemKey key(String operation) {
      return new ReviewItemKey(new OperationKey(operation), new ItemName("nominal"));
   }

   /** Every call of the recording, in order. */
   private static final class Recorded implements ProposalRecording {
      private final List<Object> told = new ArrayList<>();

      @Override
      public void identity(ProposalId id, TeamSpaceId teamSpaceId) {
         told.add(List.of(id, teamSpaceId));
      }

      @Override
      public void delivery(ProposedDelivery proposed) {
         told.add(proposed);
      }

      @Override
      public void edited(PullRequestText text) {
         told.add(text);
      }

      @Override
      public void approved(DeliveryContent content) {
         told.add(content);
      }

      @Override
      public void item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision) {
         told.add(List.of(key, provenance, severity, decision));
      }

      @Override
      public void notes(List<ProposalNote> notes) {
         told.add(notes);
      }

      @Override
      public void notices(List<Notice> notices) {
         told.add(notices);
      }
   }
}
