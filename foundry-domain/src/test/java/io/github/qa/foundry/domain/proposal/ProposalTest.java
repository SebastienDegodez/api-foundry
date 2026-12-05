package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.math.BigDecimal;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.function.Consumer;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * P-I3, unique item keys and decisions on items of the proposal, P-I4, a
 * proposal known by its identifier within its team space, and what a proposal
 * tells about itself: technical guards and reads no scenario of story #23
 * reaches, since its proposals come from GenerateExamples.
 */
class ProposalTest {
   private static final ValueConformance CONFORMING = (delivery, key, edit) -> ConformanceFindings.none();
   private static final ProposalId PROPOSAL = new ProposalId("proposal-1");
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final ReviewItemKey READ_PASTRY = key("GET /pastry/{name}");
   private static final ReviewItemKey LIST_PASTRIES = key("GET /pastry");
   private static final ProposedContent CONTENT = new ProposedContent(
         new ProposalSubject(ApiIdentity.of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
         new ProposedFiles(List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples"))),
         new CoverageReport(List.of()));
   private static final DeliveryChecks ALL_PASSED = candidate -> candidate.report(List.of(
         CheckResult.passed(DeliveryCheck.OPENAPI_VALID), CheckResult.passed(DeliveryCheck.API_EXAMPLES_VALID),
         CheckResult.passed(DeliveryCheck.OPERATION_KEYS_CONFORM), CheckResult.passed(DeliveryCheck.ARAZZO_VALID)));
   private static final PullRequestText GENERATED = new PullRequestText("foundry: generated", "generated body");
   private static final PullRequestWriter WRITER = proposal -> GENERATED;
   private static final DecisionStamp CLAIRE_AT_10_42 = new DecisionStamp(new Reviewer("Claire"),
         Instant.parse("2026-11-16T10:42:00Z"));
   private static final RejectionFilter KEEP_FILES = (files, rejected) -> files;
   private static final Ruling BY_CLAIRE = new Ruling(Verdict.accepted(), CLAIRE_AT_10_42);

   @Test
   void tellsTheContractItIsDesignedFromOnlyWhenItsProducerGaveIt() {
      SourceContract contract = new SourceContract("payment-api-2.1.yaml", "openapi: 3.0.3");
      Proposal withContract = Proposal.submit(PROPOSAL, TEAM_SPACE,
            new ProposedDelivery(CONTENT, Optional.of(contract)), List.of(pending(READ_PASTRY)), List.of(), List.of());
      Proposal withoutContract = Proposal.submit(PROPOSAL, TEAM_SPACE, CONTENT, List.of(pending(READ_PASTRY)),
            List.of(), List.of());

      assertEquals(List.of(contract), contractsOf(withContract));
      assertEquals(List.of(), contractsOf(withoutContract));
   }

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
   void aCorrectionTheExampleCannotTakeChangesNeitherTheItemNorItsFiles() {
      ReviewItem accepted = ReviewItem.pending(READ_PASTRY, new Provenance("nominal", Optional.empty(),
            new ItemValues(List.of(new ValueProvenance("request.body.price", "0.01", "contract")), List.of())));
      Proposal proposal = submit(accepted);
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      Correction correction = new Correction("request.body.price", "0.10");
      ExampleCorrector refusing = (files, key, corrected) -> {
         throw new CorrectedPathNotWritable(corrected.path().text());
      };

      assertThrows(CorrectedPathNotWritable.class,
            () -> proposal.correct(READ_PASTRY, correction, CLAIRE_AT_10_42, new ExampleEditing(CONFORMING, refusing)));
      List<String> told = new ArrayList<>();
      proposal.describeTo(new ProposalDescription() {
         @Override
         public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
            told.add(decision + " " + provenance.traced().values());
         }
      });
      assertEquals(List.of("ACCEPTED " + List.of(new ValueProvenance("request.body.price", "0.01", "contract"))), told);
      assertEquals(0, proposal.pendingCount());
   }

   @Test
   void aCorrectionRewritesTheExampleAndSendsTheItemBackToPending() {
      ReviewItem accepted = ReviewItem.pending(READ_PASTRY, new Provenance("nominal", Optional.empty(),
            new ItemValues(List.of(new ValueProvenance("request.body.price", "0.01", "contract")), List.of())));
      Proposal proposal = submit(accepted);
      proposal.decide(READ_PASTRY, BY_CLAIRE);

      ProposalItemDecided decided = proposal.correct(READ_PASTRY, new Correction("request.body.price", "0.10"),
            CLAIRE_AT_10_42, new ExampleEditing(CONFORMING, (files, key, corrected) -> new ProposedFiles(
                  List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", "price: 0.10")))));

      assertEquals(Verdict.corrected(new DecisionReason("request.body.price: 0.01 → 0.10")),
            decided.ruling().verdict());
      assertEquals(1, proposal.pendingCount());
   }

   @Test
   void aCorrectionTheContractRefusesChangesNeitherTheItemNorItsFilesNorAsksTheCorrector() {
      Proposal proposal = submit(pricedAt("0.01"));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      ConformanceFindings outOfEnum = new ConformanceFindings(
            List.of(new ConformanceFinding(ConformanceReason.OUT_OF_ENUM, "S, M, L")));
      List<ValueEdit> asked = new ArrayList<>();
      ValueConformance refusing = (delivery, key, edit) -> {
         asked.add(edit);
         return outOfEnum;
      };
      ExampleCorrector untouched = (files, key, corrected) -> {
         throw new AssertionError("a value out of contract is never written");
      };

      CorrectedValueOutOfContract refusal = assertThrows(CorrectedValueOutOfContract.class,
            () -> proposal.correct(READ_PASTRY, new Correction("request.body.price", "XL"), CLAIRE_AT_10_42,
                  new ExampleEditing(refusing, untouched)));

      assertEquals("request.body.price", refusal.path());
      assertSame(outOfEnum, refusal.findings());
      assertEquals(List.of(new ValueEdit("request.body.price", "XL")), asked);
      assertEquals(0, proposal.pendingCount());
   }

   @Test
   void judgesAnEditedValueOnTheContractAndFilesOfTheProposalWithoutChangingIt() {
      SourceContract contract = new SourceContract("api-pastry-2.0.yaml", "openapi: 3.0.3");
      Proposal proposal = Proposal.submit(PROPOSAL, TEAM_SPACE, new ProposedDelivery(CONTENT, Optional.of(contract)),
            List.of(pricedAt("0.01")), List.of(), List.of());
      ConformanceFindings required = new ConformanceFindings(
            List.of(new ConformanceFinding(ConformanceReason.REQUIRED_FIELD, (String) null)));
      List<String> asked = new ArrayList<>();

      ConformanceFindings found = proposal.judge(READ_PASTRY, new ValueEdit("request.body.price", null),
            (delivery, key, edit) -> {
               asked.add(delivery.contract().orElseThrow().path().value() + " " + delivery.files().stream().count()
                     + " " + key.itemName().value() + " " + edit.value().isEmpty());
               return required;
            });

      assertSame(required, found);
      assertEquals(new ConformanceDetail("", ""), found.findings().get(0).detail());
      assertEquals(List.of("api-pastry-2.0.yaml 1 nominal true"), asked);
      assertEquals(1, proposal.pendingCount());
   }

   @Test
   void judgingAValueTheItemDoesNotTraceIsRefused() {
      Proposal proposal = submit(pricedAt("0.01"));

      CorrectedValueNotTraced refusal = assertThrows(CorrectedValueNotTraced.class,
            () -> proposal.judge(READ_PASTRY, new ValueEdit("request.body.size", "XL"), CONFORMING));

      assertEquals("request.body.size", refusal.path());
   }

   @Test
   void tellsItsIdentifierContentPendingCountAndApproval() {
      Proposal proposal = submit(pending(READ_PASTRY));
      Description before = new Description();
      proposal.describeTo(before);

      proposal.decide(READ_PASTRY, BY_CLAIRE);
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);
      Description after = new Description();
      proposal.describeTo(after);

      assertEquals(List.of(PROPOSAL, CONTENT, false, 1), before.told);
      assertEquals(List.of(PROPOSAL, CONTENT, true, 0), after.told);
   }

   @Test
   void freezesItsContentAsTheApprovedSnapshot() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);

      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);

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

      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);

      assertEquals(Optional.empty(), before);
      assertEquals(Optional.of(new ArchiveName("api-pastry-2.0-examples.zip")), proposal.delivery());
   }

   @Test
   void aVerdictDecidesExceptACorrectionWhichSendsTheItemBackToPending() {
      assertEquals(new Verdict(VerdictKind.REJECTED, new DecisionReason("doublon")),
            Verdict.rejected(new DecisionReason("doublon")));
      assertEquals(new Verdict(VerdictKind.ACCEPTED, new DecisionReason("")), Verdict.accepted());
      assertEquals(Decision.ACCEPTED, Verdict.accepted().decision().itemDecision());
      assertEquals(Decision.REJECTED, Verdict.rejected(DecisionReason.none()).decision().itemDecision());
      assertEquals(Decision.PENDING, Verdict.corrected(DecisionReason.none()).decision().itemDecision());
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

      RejectionFilter filter = (files, rejected) -> {
         asked.add(rejected);
         return filtered;
      };

      DeliveryCandidate checked = proposal.deliveryCandidate(filter, WRITER);
      proposal.approve(filter, WRITER, ALL_PASSED);

      assertEquals(List.of(List.of(READ_PASTRY), List.of(READ_PASTRY)), asked);
      assertEquals(filtered, checked.files());
      assertEquals(filtered, proposal.approvedSnapshot().files());
      assertEquals(Optional.of(new ArchiveName("api-pastry-2.0-examples.zip")), proposal.delivery());
   }

   @Test
   void refusesADecisionOnceApproved() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);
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

   @Test
   void refusesTheApprovalWhileACheckFailsAndChangesNothing() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      DeliveryChecks blocked = failing(DeliveryCheck.API_EXAMPLES_VALID,
            new CheckFinding(FindingReason.UNKNOWN_PROPERTY, "examples/x.yaml", "comment"));

      DeliveryBlocked refusal = assertThrows(DeliveryBlocked.class,
            () -> proposal.approve(KEEP_FILES, WRITER, blocked));

      assertEquals(List.of(DeliveryCheck.API_EXAMPLES_VALID),
            refusal.failed().stream().map(CheckResult::check).toList());
      assertThrows(ArchiveUnavailable.class, proposal::approvedSnapshot);
   }

   @Test
   void checksThePendingItemsBeforeTheChecks() {
      Proposal proposal = submit(pending(READ_PASTRY));
      DeliveryChecks blocked = failing(DeliveryCheck.NO_SECRET,
            new CheckFinding(FindingReason.SECRET_FOUND, "f", "private-key"));

      assertThrows(ApprovalRefused.class, () -> proposal.approve(KEEP_FILES, WRITER, blocked));
   }

   @Test
   void keepsTheEditedDescriptionInTheApprovedSnapshotThenFreezesIt() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      List<PullRequestText> told = new ArrayList<>();
      ProposalDescription texts = new ProposalDescription() {
         @Override
         public void pullRequestText(PullRequestText text) {
            told.add(text);
         }

         @Override
         public void approvedPullRequestText(PullRequestText text) {
            told.add(text);
         }
      };
      proposal.describeTo(texts);

      proposal.editPullRequestDescription(new PullRequestText("first", "draft"));
      proposal.editPullRequestDescription(new PullRequestText("foundry: examples", "reviewed"));
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);
      proposal.describeTo(texts);

      assertEquals(List.of(new PullRequestText("foundry: examples", "reviewed")), told);
      assertEquals(new PullRequestText("foundry: examples", "reviewed"), proposal.approvedSnapshot().description());
      assertThrows(PullRequestDescriptionFrozen.class,
            () -> proposal.editPullRequestDescription(new PullRequestText("late", "")));
      assertEquals(CONTENT, proposal.deliveryCandidate(KEEP_FILES, WRITER).proposed());
   }

   @Test
   void freezesTheGeneratedDescriptionWhenNobodyEditedIt() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);

      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);

      assertEquals(GENERATED, proposal.approvedSnapshot().description());
   }

   @Test
   void writesNoGeneratedDescriptionOnceAPersonEditedIt() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      PullRequestText edited = new PullRequestText("foundry: edited", "edited body");
      proposal.editPullRequestDescription(edited);
      PullRequestWriter unusable = unwritten -> {
         throw new AssertionError("the generated description is not needed");
      };

      assertEquals(edited, proposal.deliveryCandidate(KEEP_FILES, unusable).content().description());
      proposal.approve(KEEP_FILES, unusable, ALL_PASSED);

      assertEquals(edited, proposal.approvedSnapshot().description());
   }

   @Test
   void freezesExactlyTheCandidateTheChecksRead() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      List<DeliveryCandidate> checked = new ArrayList<>();

      proposal.approve(KEEP_FILES, WRITER, candidate -> {
         checked.add(candidate);
         return ALL_PASSED.check(candidate);
      });

      assertEquals(checked.get(0).content(), proposal.approvedSnapshot().content());
   }

   @Test
   void refusesAReportMadeForOtherContent() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      DeliveryCandidate other = new DeliveryCandidate(new DeliveryContent(CONTENT, GENERATED), Optional.empty());

      assertThrows(IllegalArgumentException.class,
            () -> proposal.approve(KEEP_FILES, WRITER, candidate -> ALL_PASSED.check(other)));
      assertThrows(ArchiveUnavailable.class, proposal::approvedSnapshot);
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

   @Test
   void approvesWhenNobodyApprovedYetThenDeliversTheFrozenSnapshot() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);

      ApprovedSnapshot snapshot = proposal.approvedForDelivery(KEEP_FILES, WRITER, ALL_PASSED);

      assertEquals(proposal.approvedSnapshot(), snapshot);
      assertEquals(GENERATED, snapshot.description());
      assertEquals(new BranchName("foundry/api-pastry-2.0-proposal"), snapshot.deliveryBranch(PROPOSAL));
   }

   @Test
   void deliversAnApprovedProposalAsFrozenWithoutApprovingAgain() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);
      ApprovedSnapshot frozen = proposal.approvedSnapshot();
      PullRequestWriter other = unused -> new PullRequestText("foundry: other", "other body");

      ApprovedSnapshot snapshot = proposal.approvedForDelivery(KEEP_FILES, other,
            failing(DeliveryCheck.OPENAPI_VALID, new CheckFinding(FindingReason.SECRET_FOUND, "f", "token")));

      assertSame(frozen, snapshot);
   }

   @Test
   void refusesTheDeliveryWhileACheckFailsAndApprovesNothing() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      DeliveryChecks blocked = failing(DeliveryCheck.API_EXAMPLES_VALID,
            new CheckFinding(FindingReason.UNKNOWN_PROPERTY, "examples/x.yaml", "comment"));

      assertThrows(DeliveryBlocked.class, () -> proposal.approvedForDelivery(KEEP_FILES, WRITER, blocked));
      assertThrows(ArchiveUnavailable.class, proposal::approvedSnapshot);
   }

   @Test
   void opensThePullRequestOfTheSnapshotOntoItsBase() {
      Proposal proposal = submit(pending(READ_PASTRY));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      ApprovedSnapshot snapshot = proposal.approvedForDelivery(KEEP_FILES, WRITER, ALL_PASSED);
      RepositoryBranch base = RepositoryBranch.of(Forge.GITHUB, "payments/api-pastry", "main");

      PullRequestDelivery delivery = PullRequestDelivery.of(base, new ProposalId("7f3a9c2e-41d0-4b8e-9c3a-0e5f"),
            snapshot);

      assertEquals(base, delivery.base());
      assertEquals(new BranchName("foundry/api-pastry-2.0-7f3a9c2e"), delivery.branch());
      assertEquals(snapshot.files(), delivery.files());
      assertEquals(List.of(), delivery.expected());
      assertEquals(GENERATED, delivery.description());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"api..pastry.2.0.|foundry/api.pastry.2.0.-proposal",
         ".hidden/api pastry|foundry/hidden-api-pastry-proposal", "...|foundry/-proposal",
         "api-pastry.lock|foundry/api-pastry.lock-proposal"})
   void namesTheBranchOfAnyStemAsGitAcceptsIt(String stem, String branch) {
      ProposedContent content = new ProposedContent(
            new ProposalSubject(ApiIdentity.of("API Pastry", "2.0"), new FileStem(stem)), new ProposedFiles(List.of()),
            new CoverageReport(List.of()));

      assertEquals(new BranchName(branch),
            new ApprovedSnapshot(new DeliveryContent(content, GENERATED)).deliveryBranch(PROPOSAL));
   }

   private static final AcceptanceSafeguards DELIVERABLE = new AcceptanceSafeguards(() -> true, decided -> {
   });

   private static final Consumer<ProposalItemDecided> NO_JOURNAL = decided -> {
   };

   @Test
   void theTeamRuleAcceptsOnlyThePendingItemsAtOrAboveItsThresholdWithoutAnOriginForAPersonNorANote() {
      ReviewItem contract = valued(key("GET /contract"), List.of("contract"), List.of());
      ReviewItem generated = valued(key("GET /generated"), List.of("contract", "generators.format v1"), List.of());
      ReviewItem byAi = valued(key("GET /ai"), List.of("contract", "contract", "contract", "ai copilot-cli gpt-4.1"),
            List.of());
      ReviewItem noted = valued(key("GET /noted"), List.of("contract"),
            List.of(new ItemNote("request.body.price", "ObservedTemplate")));
      ReviewItem untraced = pending(key("GET /untraced"));
      ReviewItem decided = valued(key("GET /decided"), List.of("contract"), List.of());
      Proposal proposal = submit(contract, generated, byAi, noted, untraced, decided);
      proposal.decide(key("GET /decided"), new Ruling(Verdict.rejected(DecisionReason.none()), CLAIRE_AT_10_42));
      Instant at = Instant.parse("2026-12-04T11:02:00Z");

      List<ProposalItemDecided> accepted = proposal.acceptAutomatically(new AcceptanceRule(new BigDecimal("0.81")), at,
            DELIVERABLE);

      assertEquals(List.of(new ProposalItemDecided(new DecidedItem(PROPOSAL, key("GET /contract")),
            new Ruling(Verdict.automaticallyAccepted(new DecisionReason("1.00 ≥ 0.81")),
                  new DecisionStamp(Reviewer.TEAM_RULE, at)))),
            accepted);
      assertEquals(4, proposal.pendingCount());
      assertEquals(List.of(),
            proposal.acceptAutomatically(new AcceptanceRule(new BigDecimal("0.81")), at, DELIVERABLE));
   }

   @Test
   void theTeamRuleDecidesNothingOnceApproved() {
      Proposal proposal = submit(valued(READ_PASTRY, List.of("contract"), List.of()));
      proposal.decide(READ_PASTRY, BY_CLAIRE);
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);

      assertEquals(List.of(), proposal.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO),
            Instant.parse("2026-12-04T11:02:00Z"), DELIVERABLE));
   }

   @Test
   void aCancelledAutomaticAcceptanceBeforeApprovalAwaitsAPersonAgain() {
      Proposal proposal = submit(valued(READ_PASTRY, List.of("contract"), List.of()));
      proposal.acceptAutomatically(new AcceptanceRule(new BigDecimal("0.90")), Instant.parse("2026-12-04T11:02:00Z"),
            DELIVERABLE);

      CancelledAcceptance cancelled = proposal.cancelAutomaticAcceptance(READ_PASTRY, CLAIRE_AT_10_42,
            new ProposalId("withdrawal"), KEEP_FILES, NO_JOURNAL);

      assertEquals(Optional.empty(), cancelled.withdrawal());
      assertEquals(VerdictKind.ACCEPTANCE_CANCELLED, cancelled.decided().ruling().verdict().decision());
      assertEquals("", cancelled.decided().ruling().verdict().reason().text());
      assertEquals(1, proposal.pendingCount());
      assertThrows(AutomaticAcceptanceNotFound.class, () -> proposal.cancelAutomaticAcceptance(READ_PASTRY,
            CLAIRE_AT_10_42, new ProposalId("withdrawal"), KEEP_FILES, NO_JOURNAL));
   }

   @Test
   void anItemAPersonAcceptedHasNoAutomaticAcceptanceToCancel() {
      Proposal proposal = submit(valued(READ_PASTRY, List.of("contract"), List.of()));
      proposal.decide(READ_PASTRY, BY_CLAIRE);

      AutomaticAcceptanceNotFound refused = assertThrows(AutomaticAcceptanceNotFound.class,
            () -> proposal.cancelAutomaticAcceptance(READ_PASTRY, CLAIRE_AT_10_42, new ProposalId("withdrawal"),
                  KEEP_FILES, NO_JOURNAL));
      assertEquals(READ_PASTRY, refused.key());
      assertEquals("AutomaticAcceptanceNotFound", refused.getMessage());
   }

   @Test
   void aCancelledAutomaticAcceptanceAfterApprovalProposesTheWithdrawalFromTheSameContract() {
      SourceContract contract = new SourceContract("api-pastry-2.0.yaml", "openapi: 3.0.3");
      Proposal proposal = Proposal.submit(PROPOSAL, TEAM_SPACE, new ProposedDelivery(CONTENT, Optional.of(contract)),
            List.of(valued(READ_PASTRY, List.of("contract"), List.of())), List.of(), List.of());
      proposal.acceptAutomatically(new AcceptanceRule(new BigDecimal("0.90")), Instant.parse("2026-12-04T11:02:00Z"),
            DELIVERABLE);
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);
      List<List<ReviewItemKey>> filtered = new ArrayList<>();

      CancelledAcceptance cancelled = proposal.cancelAutomaticAcceptance(READ_PASTRY, CLAIRE_AT_10_42,
            new ProposalId("withdrawal"), (files, rejected) -> {
               filtered.add(rejected);
               return new ProposedFiles(List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", "")));
            }, NO_JOURNAL);

      Proposal withdrawal = cancelled.withdrawal().orElseThrow();
      assertEquals("withdrawal", cancelled.decided().ruling().verdict().reason().text());
      assertEquals(List.of(List.of(READ_PASTRY)), filtered);
      assertTrue(withdrawal.isIdentifiedBy(new ProposalId("withdrawal"), TEAM_SPACE));
      assertEquals(List.of(contract), contractsOf(withdrawal));
      assertEquals(0, withdrawal.pendingCount());
      assertEquals(List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")),
            proposal.approvedSnapshot().files().stream().toList());
   }

   @Test
   void theTeamRuleAcceptsNothingWhileTheChecksFindSomething() {
      Proposal proposal = submit(valued(READ_PASTRY, List.of("contract"), List.of()));

      assertEquals(List.of(), proposal.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO),
            Instant.parse("2026-12-04T11:02:00Z"), new AcceptanceSafeguards(() -> false, NO_JOURNAL)));
      assertEquals(1, proposal.pendingCount());
   }

   @Test
   void anAcceptanceTheJournalCouldNotKeepLeavesItsItemAndTheNextOnesPending() {
      Proposal proposal = submit(valued(key("GET /first"), List.of("contract"), List.of()),
            valued(key("GET /second"), List.of("contract"), List.of()),
            valued(key("GET /third"), List.of("contract"), List.of()));
      List<ProposalItemDecided> journaled = new ArrayList<>();
      AcceptanceSafeguards failingOnTheSecond = new AcceptanceSafeguards(() -> true, decided -> {
         if (!journaled.isEmpty()) {
            throw new IllegalStateException("journal full");
         }
         journaled.add(decided);
      });

      assertThrows(IllegalStateException.class, () -> proposal.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO),
            Instant.parse("2026-12-04T11:02:00Z"), failingOnTheSecond));

      assertEquals(List.of(new DecidedItem(PROPOSAL, key("GET /first"))),
            journaled.stream().map(ProposalItemDecided::item).toList());
      assertEquals(2, proposal.pendingCount());
      proposal.cancelAutomaticAcceptance(key("GET /first"), CLAIRE_AT_10_42, new ProposalId("withdrawal"), KEEP_FILES,
            NO_JOURNAL);
      assertThrows(AutomaticAcceptanceNotFound.class, () -> proposal.cancelAutomaticAcceptance(key("GET /second"),
            CLAIRE_AT_10_42, new ProposalId("withdrawal"), KEEP_FILES, NO_JOURNAL));
   }

   @Test
   void aCancellationTheJournalCouldNotKeepLeavesTheAcceptanceAsItWas() {
      Proposal proposal = submit(valued(READ_PASTRY, List.of("contract"), List.of()));
      proposal.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO), Instant.parse("2026-12-04T11:02:00Z"),
            DELIVERABLE);

      assertThrows(IllegalStateException.class, () -> proposal.cancelAutomaticAcceptance(READ_PASTRY, CLAIRE_AT_10_42,
            new ProposalId("withdrawal"), KEEP_FILES, decided -> {
               throw new IllegalStateException("journal full");
            }));

      assertEquals(0, proposal.pendingCount());
      proposal.cancelAutomaticAcceptance(READ_PASTRY, CLAIRE_AT_10_42, new ProposalId("withdrawal"), KEEP_FILES,
            NO_JOURNAL);
      assertEquals(1, proposal.pendingCount());
   }

   @Test
   void eachWithdrawalAfterApprovalLeavesOutEveryAcceptanceWithdrawnSoFarAndOneIsWithdrawnOnce() {
      Proposal proposal = submit(valued(key("GET /a"), List.of("contract"), List.of()),
            valued(key("GET /b"), List.of("contract"), List.of()));
      proposal.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO), Instant.parse("2026-12-04T11:02:00Z"),
            DELIVERABLE);
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);
      List<List<ReviewItemKey>> filtered = new ArrayList<>();
      RejectionFilter recording = (files, rejected) -> {
         filtered.add(rejected);
         return files;
      };

      proposal.cancelAutomaticAcceptance(key("GET /a"), CLAIRE_AT_10_42, new ProposalId("w1"), recording, NO_JOURNAL);
      proposal.cancelAutomaticAcceptance(key("GET /b"), CLAIRE_AT_10_42, new ProposalId("w2"), recording, NO_JOURNAL);

      assertEquals(List.of(List.of(key("GET /a")), List.of(key("GET /a"), key("GET /b"))), filtered);
      assertThrows(AutomaticAcceptanceNotFound.class, () -> proposal.cancelAutomaticAcceptance(key("GET /a"),
            CLAIRE_AT_10_42, new ProposalId("w3"), recording, NO_JOURNAL));
      assertEquals(2, filtered.size());
      assertEquals(0, proposal.pendingCount());
   }

   @Test
   void onlyAnApprovedProposalWhoseEveryItemTheRuleAcceptedQualifiesForAnAutomaticMerge() {
      Proposal proposal = submit(valued(key("GET /a"), List.of("contract"), List.of()),
            valued(key("GET /b"), List.of("contract"), List.of()));
      proposal.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO), Instant.parse("2026-12-04T11:02:00Z"),
            DELIVERABLE);

      assertEquals(Optional.of(MergeStopCause.NOT_APPROVED), proposal.automaticMergeHold());
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);
      assertEquals(Optional.empty(), proposal.automaticMergeHold());
      proposal.cancelAutomaticAcceptance(key("GET /b"), CLAIRE_AT_10_42, new ProposalId("w1"), KEEP_FILES, NO_JOURNAL);
      assertEquals(Optional.of(MergeStopCause.NOT_ACCEPTED_BY_RULE), proposal.automaticMergeHold());
   }

   @Test
   void anItemAPersonDecidedOrAProposalWithoutItemNeverQualifiesForAnAutomaticMerge() {
      Proposal byClaire = submit(valued(key("GET /a"), List.of("contract"), List.of()),
            valued(key("GET /b"), List.of("contract"), List.of()));
      byClaire.decide(key("GET /a"), BY_CLAIRE);
      byClaire.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO), Instant.parse("2026-12-04T11:02:00Z"),
            DELIVERABLE);
      byClaire.approve(KEEP_FILES, WRITER, ALL_PASSED);
      Proposal empty = submit();
      empty.approve(KEEP_FILES, WRITER, ALL_PASSED);

      assertEquals(Optional.of(MergeStopCause.NOT_ACCEPTED_BY_RULE), byClaire.automaticMergeHold());
      assertEquals(Optional.of(MergeStopCause.NOT_ACCEPTED_BY_RULE), empty.automaticMergeHold());
   }

   @Test
   void aNoteOfTheProducerOnTheWholeProposalKeepsItFromAnAutomaticMergeButANoticeDoesNot() {
      ReviewItem item = valued(READ_PASTRY, List.of("contract"), List.of());
      Proposal noted = Proposal.submit(PROPOSAL, TEAM_SPACE, CONTENT, List.of(item), List.of(),
            List.of(new ProposalNote("Something", List.of())));
      Proposal noticed = Proposal.submit(PROPOSAL, TEAM_SPACE, CONTENT,
            List.of(valued(READ_PASTRY, List.of("contract"), List.of())),
            List.of(new Notice(new OperationKey("GET /pastry"), "NoDeclaredErrorResponse")));
      List.of(noted, noticed).forEach(proposal -> {
         proposal.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO), Instant.parse("2026-12-04T11:02:00Z"),
               DELIVERABLE);
         proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);
      });

      assertEquals(Optional.of(MergeStopCause.PRODUCER_REPORTS), noted.automaticMergeHold());
      assertEquals(Optional.empty(), noticed.automaticMergeHold());
   }

   @Test
   void journalsTheAutomaticMergeOfEveryItemInTheNameOfTheRuleWithoutChangingThem() {
      Proposal proposal = submit(valued(key("GET /a"), List.of("contract"), List.of()),
            valued(key("GET /b"), List.of("contract"), List.of()));
      proposal.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO), Instant.parse("2026-12-04T11:02:00Z"),
            DELIVERABLE);
      List<ProposalItemDecided> journaled = new ArrayList<>();
      Verdict merged = Verdict.automaticallyMerged(new DecisionReason("https://github.com/o/r/pull/42 · 9f8e"));

      List<ProposalItemDecided> entries = proposal.journalAutomaticMerge(merged, Instant.parse("2026-12-04T11:05:00Z"),
            journaled::add);

      Ruling byTheRule = new Ruling(merged,
            new DecisionStamp(Reviewer.TEAM_RULE, Instant.parse("2026-12-04T11:05:00Z")));
      assertEquals(List.of(new ProposalItemDecided(new DecidedItem(PROPOSAL, key("GET /a")), byTheRule),
            new ProposalItemDecided(new DecidedItem(PROPOSAL, key("GET /b")), byTheRule)), entries);
      assertEquals(entries, journaled);
      assertEquals(Decision.AUTOMATICALLY_ACCEPTED, VerdictKind.AUTOMATICALLY_MERGED.itemDecision());
      assertEquals(Decision.AUTOMATICALLY_ACCEPTED, VerdictKind.AUTOMATIC_MERGE_STOPPED.itemDecision());
      assertEquals(0, proposal.pendingCount());
   }

   @Test
   void journalsThePullRequestOpenedForEveryItemOfTheFrozenSnapshotWithoutChangingThem() {
      ReviewItemKey withdrawn = key("GET /withdrawn");
      Proposal proposal = submit(valued(withdrawn, List.of("contract"), List.of()), pending(READ_PASTRY),
            pending(LIST_PASTRIES));
      proposal.decide(READ_PASTRY, new Ruling(Verdict.rejected(new DecisionReason("doublon")), CLAIRE_AT_10_42));
      proposal.decide(LIST_PASTRIES, BY_CLAIRE);
      proposal.acceptAutomatically(new AcceptanceRule(BigDecimal.ZERO), Instant.parse("2026-12-04T11:02:00Z"),
            DELIVERABLE);
      proposal.approve(KEEP_FILES, WRITER, ALL_PASSED);
      proposal.cancelAutomaticAcceptance(withdrawn, CLAIRE_AT_10_42, new ProposalId("withdrawal"), KEEP_FILES,
            NO_JOURNAL);
      List<ProposalItemDecided> journaled = new ArrayList<>();
      Ruling opened = new Ruling(Verdict.pullRequestOpened(new DecisionReason("https://github.com/o/r/pull/42")),
            CLAIRE_AT_10_42);

      List<ProposalItemDecided> entries = proposal.journalPullRequest(opened, journaled::add);

      // the withdrawn item's example stays in the snapshot frozen at approval
      // (P-I2): the pull request delivers it, the rejected one never
      assertEquals(List.of(new ProposalItemDecided(new DecidedItem(PROPOSAL, withdrawn), opened),
            new ProposalItemDecided(new DecidedItem(PROPOSAL, LIST_PASTRIES), opened)), entries);
      assertEquals(entries, journaled);
      assertEquals(VerdictKind.PULL_REQUEST_OPENED, opened.verdict().decision());
      assertEquals(Decision.ACCEPTED, VerdictKind.PULL_REQUEST_OPENED.itemDecision());
      assertEquals(0, proposal.pendingCount());
   }

   @Test
   void aRuleHoldsAThresholdBetweenZeroAndOne() {
      assertThrows(IllegalArgumentException.class, () -> new AcceptanceRule(new BigDecimal("-0.01")));
      assertThrows(IllegalArgumentException.class, () -> new AcceptanceRule(new BigDecimal("1.01")));
      assertEquals(BigDecimal.ONE, new AcceptanceRule(BigDecimal.ONE).threshold());
   }

   private static ReviewItem valued(ReviewItemKey key, List<String> origins, List<ItemNote> notes) {
      return ReviewItem.pending(key,
            new Provenance("nominal", Optional.empty(),
                  new ItemValues(origins.stream()
                        .map(origin -> new ValueProvenance("response.body." + origin.length(), "1", origin)).toList(),
                        notes)));
   }

   private static DeliveryChecks failing(DeliveryCheck failed, CheckFinding finding) {
      return candidate -> candidate.report(List
            .of(DeliveryCheck.OPENAPI_VALID, DeliveryCheck.API_EXAMPLES_VALID, DeliveryCheck.OPERATION_KEYS_CONFORM,
                  DeliveryCheck.ARAZZO_VALID)
            .stream()
            .map(check -> check == failed ? new CheckResult(check, List.of(finding)) : CheckResult.passed(check))
            .toList());
   }

   private static ReviewItem pricedAt(String price) {
      return ReviewItem.pending(READ_PASTRY, new Provenance("nominal", Optional.empty(),
            new ItemValues(List.of(new ValueProvenance("request.body.price", price, "contract")), List.of())));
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

   private static List<SourceContract> contractsOf(Proposal proposal) {
      List<SourceContract> told = new ArrayList<>();
      proposal.describeTo(new ProposalDescription() {
         @Override
         public void contract(SourceContract contract) {
            told.add(contract);
         }
      });
      return told;
   }
}
