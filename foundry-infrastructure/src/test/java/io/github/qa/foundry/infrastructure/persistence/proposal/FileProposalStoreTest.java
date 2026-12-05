package io.github.qa.foundry.infrastructure.persistence.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.proposal.CheckResult;
import io.github.qa.foundry.domain.proposal.CoverageGap;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ItemValues;
import io.github.qa.foundry.domain.proposal.Notice;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalChangedMeanwhile;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ProposalRecording;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedDelivery;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import io.github.qa.foundry.domain.proposal.RepresentedCalls;
import io.github.qa.foundry.domain.proposal.ReviewItem;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.Ruling;
import io.github.qa.foundry.domain.proposal.ScenarioProvenance;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.proposal.TraceSource;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.proposal.Verdict;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Clock;
import java.time.Instant;
import java.time.ZoneOffset;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * Proposals survive a restart, every replica sharing the directory serves the
 * same ones, and those older than the retention are forgotten (EP-008-S06
 * AC-01, AC-02, AC-03; P-I4).
 */
class FileProposalStoreTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ReviewItemKey READ_PAYMENT = key("GET /payments/{id}");
   private static final ReviewItemKey CREATE_PAYMENT = key("POST /payments");
   private static final Instant MONDAY = Instant.parse("2026-11-30T09:00:00Z");
   private static final Ruling BY_KARIM = new Ruling(Verdict.accepted(),
         new DecisionStamp(new Reviewer("Karim"), Instant.parse("2026-11-30T10:00:00Z")));
   private static final DeliveryChecks ALL_PASSED = candidate -> candidate.report(List.of(
         CheckResult.passed(DeliveryCheck.OPENAPI_VALID), CheckResult.passed(DeliveryCheck.API_EXAMPLES_VALID),
         CheckResult.passed(DeliveryCheck.OPERATION_KEYS_CONFORM), CheckResult.passed(DeliveryCheck.ARAZZO_VALID)));
   private static final RejectionFilter KEEP_FILES = (files, rejected) -> files;

   @TempDir
   Path directory;

   @Test
   void aProposalUnderReviewAndItsDecisionsSurviveARestart() {
      FileProposalStore store = store(MONDAY);
      Proposal proposal = submitted("proposal-1");
      proposal.decide(READ_PAYMENT, BY_KARIM);
      proposal.editPullRequestDescription(new PullRequestText("foundry: payments", "reviewed by Karim"));
      store.save(proposal);

      Proposal restarted = store(MONDAY).find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow();

      assertEquals(recordOf(proposal), recordOf(restarted));
      assertEquals(1, restarted.pendingCount());
   }

   @Test
   void anApprovedProposalComesBackWithItsSnapshot() {
      FileProposalStore store = store(MONDAY);
      Proposal proposal = submitted("proposal-1");
      proposal.decide(READ_PAYMENT, BY_KARIM);
      proposal.decide(CREATE_PAYMENT, BY_KARIM);
      proposal.approve(KEEP_FILES, written -> new PullRequestText("generated", "body"), ALL_PASSED);
      store.save(proposal);

      Proposal restarted = store(MONDAY).find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow();

      assertEquals(recordOf(proposal), recordOf(restarted));
      assertEquals(proposal.approvedSnapshot(), restarted.approvedSnapshot());
   }

   @Test
   void twoReplicasSharingTheDirectorySeeEachOthersDecisions() {
      FileProposalStore first = store(MONDAY);
      FileProposalStore second = store(MONDAY);
      first.save(submitted("proposal-1"));

      Proposal onSecond = second.find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow();
      onSecond.decide(READ_PAYMENT, BY_KARIM);
      second.save(onSecond);

      Proposal onFirst = first.find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow();
      assertEquals(1, onFirst.pendingCount());
      assertEquals(List.of(new ProposalId("proposal-1")), ids(first.allIn(PAYMENTS)));
   }

   @Test
   void aDecisionSavedOnAProposalChangedMeanwhileByAnotherReplicaIsRefused() {
      FileProposalStore first = store(MONDAY);
      FileProposalStore second = store(MONDAY);
      first.save(submitted("proposal-1"));
      Proposal onFirst = first.find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow();
      Proposal onSecond = second.find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow();
      onFirst.decide(READ_PAYMENT, BY_KARIM);
      onFirst.decide(CREATE_PAYMENT, BY_KARIM);
      onFirst.approve(KEEP_FILES, written -> new PullRequestText("generated", "body"), ALL_PASSED);
      first.save(onFirst);

      onSecond.decide(READ_PAYMENT, new Ruling(Verdict.rejected(new DecisionReason("late")), BY_KARIM.stamp()));

      assertThrows(ProposalChangedMeanwhile.class, () -> second.save(onSecond));
      assertTrue(first.find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow().delivery().isPresent(),
            "the approval stays");
   }

   @Test
   void twoRequestsOfOneReplicaCannotLoseEachOthersDecision() {
      FileProposalStore store = store(MONDAY);
      store.save(submitted("proposal-1"));
      Proposal once = store.find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow();
      Proposal twice = store.find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow();
      once.decide(READ_PAYMENT, BY_KARIM);
      store.save(once);
      twice.decide(CREATE_PAYMENT, BY_KARIM);

      assertThrows(ProposalChangedMeanwhile.class, () -> store.save(twice));
      assertEquals(1, store.find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow().pendingCount());
   }

   @Test
   void aProposalLoadedThenForgottenIsNotWrittenAgain() {
      FileProposalStore store = store(MONDAY);
      store.save(submitted("proposal-1"));
      Proposal loaded = store.find(new ProposalId("proposal-1"), PAYMENTS).orElseThrow();
      store.forgetSubmittedBefore(PAYMENTS, MONDAY.plusSeconds(1));
      loaded.decide(READ_PAYMENT, BY_KARIM);

      assertThrows(ProposalChangedMeanwhile.class, () -> store.save(loaded));
      assertEquals(List.of(), store.allIn(PAYMENTS));
   }

   @Test
   void aDirectoryThatNamesNoTeamSpaceIsSkipped() throws IOException {
      store(MONDAY).save(submitted("proposal-1"));
      Files.createDirectories(directory.resolve("Not a team space!").resolve("proposals"));

      assertEquals(List.of(PAYMENTS), store(MONDAY).teamSpaces());
   }

   @Test
   void aTeamSpaceSeesOnlyItsOwnProposalsInTheOrderTheyWereSubmitted() {
      store(MONDAY.plusSeconds(60)).save(submitted("proposal-late"));
      store(MONDAY).save(submitted("proposal-early"));
      store(MONDAY).save(Proposal.submit(new ProposalId("proposal-1"), new TeamSpaceId("claims-team"), delivery(),
            List.of(ReviewItem.pending(READ_PAYMENT, new Provenance("nominal"))), List.of(), List.of()));

      FileProposalStore store = store(MONDAY);

      assertEquals(List.of(new ProposalId("proposal-early"), new ProposalId("proposal-late")),
            ids(store.allIn(PAYMENTS)));
      assertEquals(Optional.empty(), store.find(new ProposalId("proposal-1"), PAYMENTS));
      assertEquals(List.of(new TeamSpaceId("claims-team"), PAYMENTS), store.teamSpaces());
   }

   @Test
   void aProposalSubmittedBeforeTheRetentionIsForgottenAndASavedOneKeepsItsSubmission() {
      store(MONDAY).save(submitted("proposal-old"));
      FileProposalStore later = store(MONDAY.plusSeconds(3600));
      later.save(submitted("proposal-new"));
      Proposal old = later.find(new ProposalId("proposal-old"), PAYMENTS).orElseThrow();
      old.decide(READ_PAYMENT, BY_KARIM);
      later.save(old);

      later.forgetSubmittedBefore(PAYMENTS, MONDAY.plusSeconds(60));

      assertEquals(List.of(new ProposalId("proposal-new")), ids(store(MONDAY).allIn(PAYMENTS)));
      assertEquals(Optional.empty(), later.find(new ProposalId("proposal-old"), PAYMENTS));
   }

   @Test
   void anUnreadableProposalIsSkippedAndForgottenByTheRetention() throws IOException {
      FileProposalStore store = store(MONDAY);
      store.save(submitted("proposal-1"));
      Path file = proposalFiles().get(0);
      Files.writeString(file, "{\"id\": ");

      assertEquals(Optional.empty(), store(MONDAY).find(new ProposalId("proposal-1"), PAYMENTS));
      assertEquals(List.of(), store(MONDAY).allIn(PAYMENTS));

      store(MONDAY).forgetSubmittedBefore(PAYMENTS, Instant.now().plusSeconds(60));

      assertTrue(proposalFiles().isEmpty());
   }

   private List<Path> proposalFiles() throws IOException {
      try (Stream<Path> files = Files.list(directory.resolve(PAYMENTS.value()).resolve("proposals"))) {
         return files.filter(file -> file.toString().endsWith(".json")).toList();
      }
   }

   private FileProposalStore store(Instant now) {
      return new FileProposalStore(directory, Clock.fixed(now, ZoneOffset.UTC));
   }

   private static Proposal submitted(String id) {
      Provenance traced = new Provenance("boundary-values", Optional.of(new AlgorithmRef("bva", 2)),
            new ItemValues(List.of(new ValueProvenance("request.body.amount", "0.01", "contract")),
                  List.of(new ItemNote("request.body.currency", "NoConstraint"))),
            new TraceSource(Optional.of(new ScenarioProvenance("payments.feature:12", "#pay")),
                  Optional.of(new RepresentedCalls(3))));
      return Proposal.submit(new ProposalId(id), PAYMENTS, delivery(),
            List.of(ReviewItem.pending(READ_PAYMENT, new Provenance("nominal")),
                  ReviewItem.pending(CREATE_PAYMENT, traced, Severity.BREAKING)),
            List.of(new Notice(new OperationKey("DELETE /payments/{id}"), "NoExample")),
            List.of(new ProposalNote("ContractUnreadable", List.of("payment-api-2.1.yaml"))));
   }

   private static ProposedDelivery delivery() {
      return new ProposedDelivery(new ProposedContent(
            new ProposalSubject(ApiIdentity.of("Payment API", "2.1"), new FileStem("payment-api-2.1")),
            new ProposedFiles(List.of(new ProposedFile("examples/payment-api-2.1.examples.yaml", "kind: APIExamples"))),
            new CoverageReport(List.of(new CoverageGap(new OperationKey("POST /payments"), "request.body.currency",
                  new Provenance("boundary-values"), "NoConstraint")))),
            Optional.of(new SourceContract("payment-api-2.1.yaml", "openapi: 3.0.3")));
   }

   private static List<ProposalId> ids(List<Proposal> proposals) {
      List<ProposalId> ids = new ArrayList<>();
      proposals.forEach(proposal -> proposal.recordTo(new Recorded() {
         @Override
         public void identity(ProposalId id, TeamSpaceId teamSpaceId) {
            ids.add(id);
         }
      }));
      return ids;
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
   private static class Recorded implements ProposalRecording {
      final List<Object> told = new ArrayList<>();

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
