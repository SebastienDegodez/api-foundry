package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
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
   private static final CheckReport ALL_PASSED = new CheckReport(
         Arrays.stream(DeliveryCheck.values()).map(CheckResult::passed).toList());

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

      ReviewItemNotFound refusal = assertThrows(ReviewItemNotFound.class, () -> proposal.accept(LIST_PASTRIES));

      assertEquals(LIST_PASTRIES, refusal.key());
      assertEquals(1, proposal.pendingCount());
   }

   @Test
   void recordsTheAcceptanceOfAnItem() {
      Proposal proposal = submit(pending(READ_PASTRY), pending(LIST_PASTRIES));

      proposal.accept(READ_PASTRY);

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

      proposal.accept(READ_PASTRY);
      proposal.approve(ALL_PASSED);
      Description after = new Description();
      proposal.describeTo(after);

      assertEquals(List.of(PROPOSAL, CONTENT, false, 1), before.told);
      assertEquals(List.of(PROPOSAL, CONTENT, true, 0), after.told);
   }

   @Test
   void freezesItsContentAsTheApprovedSnapshot() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.accept(READ_PASTRY);

      proposal.approve(ALL_PASSED);

      ApprovedSnapshot snapshot = proposal.approvedSnapshot();
      assertEquals(new ArchiveName("api-pastry-2.0-examples.zip"), snapshot.archiveName());
      assertEquals(List.of("examples/api-pastry-2.0.examples.yaml"), snapshot.files().paths());
      assertEquals(List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")),
            snapshot.files().stream().toList());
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

   @Test
   void refusesTheApprovalWhileACheckFailsAndChangesNothing() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.accept(READ_PASTRY);
      CheckReport blocked = new CheckReport(
            Arrays.stream(
                  DeliveryCheck.values()).map(
                        check -> check == DeliveryCheck.API_EXAMPLES_VALID
                              ? new CheckResult(check,
                                    List.of(new CheckFinding(FindingReason.UNKNOWN_PROPERTY, "examples/x.yaml",
                                          "comment")))
                              : CheckResult.passed(check))
                  .toList());

      DeliveryBlocked refusal = assertThrows(DeliveryBlocked.class, () -> proposal.approve(blocked));

      assertEquals(List.of(DeliveryCheck.API_EXAMPLES_VALID),
            refusal.failed().stream().map(CheckResult::check).toList());
      assertThrows(ArchiveUnavailable.class, proposal::approvedSnapshot);
   }

   @Test
   void checksThePendingItemsBeforeTheChecks() {
      Proposal proposal = submit(pending(READ_PASTRY));
      CheckReport blocked = new CheckReport(Arrays.stream(DeliveryCheck.values())
            .map(check -> check == DeliveryCheck.NO_SECRET
                  ? new CheckResult(check, List.of(new CheckFinding(FindingReason.SECRET_FOUND, "f", "private-key")))
                  : CheckResult.passed(check))
            .toList());

      assertThrows(ApprovalRefused.class, () -> proposal.approve(blocked));
   }

   @Test
   void keepsTheEditedDescriptionInTheApprovedSnapshotThenFreezesIt() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.accept(READ_PASTRY);
      List<PullRequestText> told = new ArrayList<>();
      ProposalDescription texts = new ProposalDescription() {
         @Override
         public void pullRequestText(PullRequestText text) {
            told.add(text);
         }
      };
      proposal.describeTo(texts);

      proposal.editPullRequestDescription(new PullRequestText("first", "draft"));
      proposal.editPullRequestDescription(new PullRequestText("foundry: examples", "reviewed"));
      proposal.approve(ALL_PASSED);
      proposal.describeTo(texts);

      assertEquals(List.of(new PullRequestText("foundry: examples", "reviewed")), told);
      assertEquals(Optional.of(new PullRequestText("foundry: examples", "reviewed")),
            proposal.approvedSnapshot().description());
      assertThrows(PullRequestDescriptionFrozen.class,
            () -> proposal.editPullRequestDescription(new PullRequestText("late", "")));
      assertEquals(CONTENT, proposal.deliveryCandidate().proposed());
   }

   @Test
   void tellsTheSeverityOfEachChange() {
      Proposal proposal = submit(ReviewItem.pending(READ_PASTRY, new Provenance("nominal"), Severity.BREAKING),
            pending(LIST_PASTRIES));

      List<String> changes = new ArrayList<>();
      proposal.describeTo(new ProposalDescription() {
         @Override
         public void change(ReviewItemKey key, Severity severity) {
            changes.add(key.operation().value() + " " + severity);
         }
      });

      assertEquals(List.of("GET /pastry/{name} BREAKING", "GET /pastry COMPATIBLE"), changes);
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
