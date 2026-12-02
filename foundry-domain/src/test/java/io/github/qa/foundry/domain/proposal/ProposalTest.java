package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.ArrayList;
import java.util.Optional;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * P-I3, unique item keys and decisions on items of the proposal, P-I4, a
 * proposal known by its identifier within its team space, and what a proposal
 * tells about itself: technical guards and reads no scenario of story #23
 * reaches, since its proposals come from GenerateExamples.
 */
class ProposalTest {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-1");
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final ReviewItemKey READ_PASTRY = key("GET /pastry/{name}");
   private static final ReviewItemKey LIST_PASTRIES = key("GET /pastry");
   private static final ProposedContent CONTENT = new ProposedContent(
         new ProposalSubject(ApiIdentity.of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
         new ProposedFiles(List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples"))),
         new CoverageReport(List.of()));
   private static final DecisionStamp CLAIRE_AT_10_42 = new DecisionStamp(new Reviewer("Claire"),
         Instant.parse("2026-11-16T10:42:00Z"));
   private static final RejectionFilter KEEP_FILES = (files, rejected) -> files;
   private static final Ruling BY_CLAIRE = new Ruling(Verdict.accepted(), CLAIRE_AT_10_42);

   @Test
   void tellsTheNotesItsProducerReportsAboutTheWholeProposal() {
      List<String> parameters = new ArrayList<>(List.of("vat-numbers.yaml", "vatNumber"));
      ProposalNote unused = new ProposalNote("UnusedDictionary", parameters);
      parameters.clear();
      Proposal proposal = Proposal.submit(PROPOSAL, TEAM_SPACE, CONTENT, List.of(pending(READ_PASTRY)), List.of(),
            List.of(unused));

      List<ProposalNote> told = new ArrayList<>();
      proposal.describeTo(new ProposalDescription() {
         @Override
         public void notes(List<ProposalNote> notes) {
            told.addAll(notes);
         }
      });

      assertEquals(List.of(new ProposalNote("UnusedDictionary", List.of("vat-numbers.yaml", "vatNumber"))), told);
   }

   @Test
   void refusesASubmissionWhoseItemsRepeatAKey() {
      DuplicateReviewItem refusal = assertThrows(DuplicateReviewItem.class,
            () -> submit(pending(LIST_PASTRIES), pending(READ_PASTRY), pending(READ_PASTRY)));

      assertEquals(READ_PASTRY, refusal.key());
   }

   @Test
   void refusesADecisionOnAnItemTheProposalDoesNotHold() {
      Proposal proposal = submit(pending(READ_PASTRY));

      ReviewItemNotFound refusal = assertThrows(ReviewItemNotFound.class,
            () -> proposal.decide(LIST_PASTRIES, BY_CLAIRE));

      assertEquals(LIST_PASTRIES, refusal.key());
      assertEquals(1, proposal.pendingCount());
   }

   @Test
   void recordsTheAcceptanceOfAnItem() {
      Proposal proposal = submit(pending(READ_PASTRY), pending(LIST_PASTRIES));

      proposal.decide(READ_PASTRY, BY_CLAIRE);

      List<String> decisions = new ArrayList<>();
      proposal.describeTo(new ProposalDescription() {
         @Override
         public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
            decisions.add(key.operation().value() + " " + provenance.technique() + " " + decision);
         }
      });
      assertEquals(List.of("GET /pastry/{name} nominal ACCEPTED", "GET /pastry nominal PENDING"), decisions);
   }

   @Test
   void tellsItsIdentifierContentPendingCountAndApproval() {
      Proposal proposal = submit(pending(READ_PASTRY));
      Description before = new Description();
      proposal.describeTo(before);

      proposal.decide(READ_PASTRY, BY_CLAIRE);
      proposal.approve(KEEP_FILES);
      Description after = new Description();
      proposal.describeTo(after);

      assertEquals(List.of(PROPOSAL, CONTENT, false, 1), before.told);
      assertEquals(List.of(PROPOSAL, CONTENT, true, 0), after.told);
   }

   @Test
   void freezesItsContentAsTheApprovedSnapshot() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);

      proposal.approve(KEEP_FILES);

      ApprovedSnapshot snapshot = proposal.approvedSnapshot();
      assertEquals(new ArchiveName("api-pastry-2.0-examples.zip"), snapshot.archiveName());
      assertEquals(List.of("examples/api-pastry-2.0.examples.yaml"), snapshot.files().paths());
      assertEquals(List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")),
            snapshot.files().stream().toList());
   }

   @Test
   void tellsTheDecisionItTookWithItsAuthorReasonAndTime() {
      Proposal proposal = submit(pending(READ_PASTRY), pending(LIST_PASTRIES));
      Ruling rejection = new Ruling(Verdict.rejected(new DecisionReason("doublon")), CLAIRE_AT_10_42);

      ProposalItemDecided decided = proposal.decide(READ_PASTRY, rejection);

      assertEquals(new ProposalItemDecided(new DecidedItem(PROPOSAL, READ_PASTRY), rejection), decided);
      assertEquals(1, proposal.pendingCount());
   }

   @Test
   void deliversTheExamplesArchiveOnceApproved() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      Optional<ArchiveName> before = proposal.delivery();

      proposal.approve(KEEP_FILES);

      assertEquals(Optional.empty(), before);
      assertEquals(Optional.of(new ArchiveName("api-pastry-2.0-examples.zip")), proposal.delivery());
   }

   @Test
   void aVerdictDecides() {
      DecisionReason none = DecisionReason.none();

      assertThrows(IllegalArgumentException.class, () -> new Verdict(Decision.PENDING, none));
      assertEquals(new Verdict(Decision.REJECTED, new DecisionReason("doublon")),
            Verdict.rejected(new DecisionReason("doublon")));
      assertEquals(new Verdict(Decision.ACCEPTED, new DecisionReason("")), Verdict.accepted());
   }

   @Test
   void aReviewerHasANameAndAReasonHasAText() {
      assertThrows(IllegalArgumentException.class, () -> new Reviewer(" "));
      assertThrows(IllegalArgumentException.class, () -> new Reviewer(null));
      assertThrows(NullPointerException.class, () -> new DecisionReason(null));
   }

   @Test
   void deliversNoExampleOfARejectedItem() {
      Proposal proposal = submit(pending(READ_PASTRY), pending(LIST_PASTRIES));
      proposal.decide(READ_PASTRY, new Ruling(Verdict.rejected(new DecisionReason("doublon")), CLAIRE_AT_10_42));
      proposal.decide(LIST_PASTRIES, BY_CLAIRE);
      List<List<ReviewItemKey>> asked = new ArrayList<>();
      ProposedFiles filtered = new ProposedFiles(
            List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples, filtered")));

      proposal.approve((files, rejected) -> {
         asked.add(rejected);
         return filtered;
      });

      assertEquals(List.of(List.of(READ_PASTRY)), asked);
      assertEquals(filtered, proposal.approvedSnapshot().files());
      assertEquals(Optional.of(new ArchiveName("api-pastry-2.0-examples.zip")), proposal.delivery());
   }

   @Test
   void refusesADecisionOnceApproved() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      proposal.approve(KEEP_FILES);
      Ruling rejection = new Ruling(Verdict.rejected(new DecisionReason("doublon")), CLAIRE_AT_10_42);

      assertThrows(ProposalAlreadyApproved.class, () -> proposal.decide(READ_PASTRY, rejection));
      assertEquals(List.of(), rejectedOf(proposal));
   }

   private static List<String> rejectedOf(Proposal proposal) {
      List<String> rejected = new ArrayList<>();
      proposal.describeTo(new ProposalDescription() {
         @Override
         public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
            if (decision == Decision.REJECTED) {
               rejected.add(key.operation().value());
            }
         }
      });
      return rejected;
   }

   @Test
   void isKnownByItsIdentifierWithinItsTeamSpace() {
      Proposal proposal = submit(pending(READ_PASTRY));

      assertTrue(proposal.isIdentifiedBy(PROPOSAL, TEAM_SPACE));
      assertFalse(proposal.isIdentifiedBy(new ProposalId("proposal-2"), TEAM_SPACE));
      assertFalse(proposal.isIdentifiedBy(PROPOSAL, new TeamSpaceId("other")));
   }

   @Test
   void sharesItsIdentityOnlyWithTheSameProposal() {
      Proposal proposal = submit(pending(READ_PASTRY));

      assertTrue(proposal.sharesIdentityWith(submit(pending(LIST_PASTRIES))));
      assertFalse(proposal.sharesIdentityWith(
            Proposal.submit(new ProposalId("proposal-2"), TEAM_SPACE, CONTENT, List.of(pending(READ_PASTRY)))));
   }

   private static Proposal submit(ReviewItem... items) {
      return Proposal.submit(PROPOSAL, TEAM_SPACE, CONTENT, List.of(items));
   }

   private static ReviewItem pending(ReviewItemKey key) {
      return ReviewItem.pending(key, new Provenance("nominal"));
   }

   private static ReviewItemKey key(String operation) {
      return new ReviewItemKey(new OperationKey(operation), new ItemName("nominal"));
   }

   /** Records what a proposal tells, items aside, in the order it tells it. */
   private static final class Description implements ProposalDescription {
      private final List<Object> told = new ArrayList<>();

      @Override
      public void identifiedBy(ProposalId id) {
         told.add(id);
      }

      @Override
      public void content(ProposedContent content) {
         told.add(content);
      }

      @Override
      public void pending(int count) {
         told.add(count);
      }

      @Override
      public void approved(boolean approved) {
         told.add(approved);
      }
   }
}
