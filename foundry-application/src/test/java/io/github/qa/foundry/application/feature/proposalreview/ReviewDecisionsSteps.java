package io.github.qa.foundry.application.feature.proposalreview;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.CorrectItem;
import io.github.qa.foundry.application.proposal.command.CorrectItemHandler;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.query.DecisionEntry;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchive;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.ListDecisions;
import io.github.qa.foundry.application.proposal.query.ListDecisionsHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.proposal.CorrectedValueNotTraced;
import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.ExampleEditing;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.VerdictKind;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.nio.charset.StandardCharsets;
import java.time.Instant;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

/**
 * Bindings of review-decisions.feature: every scenario enters through the
 * commands and queries of Proposal and decision that the Review screen and
 * {@code foundry review} both call (E5.4), with an in-memory proposal store and
 * journal, a fixed clock and line-based examples files ({@link LineExamples}).
 * « Price at minimum » is an example of {@code PATCH /pastries/{name}}, every
 * other one of {@code GET /pastries/{name}}.
 */
public class ReviewDecisionsSteps {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ProposalId PASTRY = new ProposalId("api-pastry-2.0");
   private static final String REVIEWER_ORIGIN = "reviewer";

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryDecisionJournal journal = new InMemoryDecisionJournal();
   private final FixedDecisionClock clock = new FixedDecisionClock();
   private final LineExamples examples = new LineExamples();
   private final SubmitProposalHandler submitProposal = new SubmitProposalHandler(proposals::save);
   private final AcceptItemHandler acceptItem = new AcceptItemHandler(proposals, proposals::save, journal, clock);
   private final RejectItemHandler rejectItem = new RejectItemHandler(proposals, proposals::save, journal, clock);
   private final CorrectItemHandler correctItem = new CorrectItemHandler(proposals, proposals::save, journal, clock,
         new ExampleEditing((delivery, key, edit) -> ConformanceFindings.none(), examples));
   private final ApproveProposalHandler approveProposal = new ApproveProposalHandler(proposals, proposals::save,
         DeliveryGates.gate(examples, new ScriptedDeliveryChecks()));
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);
   private final ListDecisionsHandler listDecisions = new ListDecisionsHandler(journal, proposals);
   private final DownloadExamplesArchiveHandler downloadArchive = new DownloadExamplesArchiveHandler(proposals,
         files -> files.stream().map(ProposedFile::content).collect(Collectors.joining("\n"))
               .getBytes(StandardCharsets.UTF_8));

   private final Map<String, List<ValueDraft>> proposed = new LinkedHashMap<>();
   private String api;
   private boolean submitted;
   private RuntimeException refusal;

   // S1_Claire accepte « Millefeuille found » en un clic
   @Given("^la revue de « ([^»]+) » propose les exemples « ([^»]+) » et « ([^»]+) » en attente$")
   public void theReviewProposes(String proposal, String first, String second) {
      api = proposal;
      proposed.put(first, new ArrayList<>());
      proposed.put(second, new ArrayList<>());
   }

   @Given("^l'horloge de la revue marque (\\d{2}:\\d{2}) le (\\d{4}-\\d{2}-\\d{2})$")
   public void theClockOfTheReviewReads(String time, String date) {
      clock.set(instant(date, time));
   }

   @When("^Claire accepte « ([^»]+) » dans la revue$")
   public void claireAccepts(String example) {
      submitted();
      acceptItem.handle(new AcceptItem(PASTRY, PAYMENTS, key(example), new Reviewer("Claire")));
   }

   @Then("^« ([^»]+) » est accepté par (\\w+) à (\\d{2}:\\d{2}) le (\\d{4}-\\d{2}-\\d{2})$")
   public void isAcceptedBy(String example, String reviewer, String time, String date) {
      assertEquals(Decision.ACCEPTED, item(example).decision());
      DecisionEntry entry = latestEntry(example);
      assertEquals(VerdictKind.ACCEPTED, entry.decision());
      assertEquals(new Reviewer(reviewer), entry.reviewer());
      assertEquals(instant(date, time), entry.decidedAt());
   }

   @Then("^« ([^»]+) » reste en attente$")
   public void staysPending(String example) {
      assertEquals(Decision.PENDING, item(example).decision());
   }

   // S2_Claire corrige le prix de « Price at minimum » de 0.01 à 0.10
   @Given("^« ([^»]+) » propose « ([^»]+) » à « ([^»]+) »$")
   public void proposesTheValue(String example, String path, String value) {
      proposed.get(example).add(new ValueDraft(path, value, "contract"));
   }

   @When("^Claire corrige « ([^»]+) » de « ([^»]+) » à « ([^»]+) » dans la revue$")
   public void claireCorrects(String path, String example, String value) {
      submitted();
      try {
         correct(path, example, value);
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   @Then("^« ([^»]+) » propose « ([^»]+) » à « ([^»]+) », corrigé par la relectrice$")
   public void proposesTheCorrectedValue(String example, String path, String value) {
      assertEquals(Optional.of(new ValueProvenance(path, value, REVIEWER_ORIGIN)),
            item(example).values().stream().filter(traced -> traced.path().equals(path)).findFirst());
      assertTrue(
            retrieve().files().get(0).content().lines().toList().contains(LineExamples.line(key(example), path, value)),
            "the example of the proposed file carries the corrected value");
   }

   @Then("^le journal de la revue garde la correction de (\\w+) sur « ([^»]+) » : « ([^»]+) »$")
   public void theJournalKeepsTheCorrection(String reviewer, String example, String reason) {
      DecisionEntry entry = latestEntry(example);
      assertEquals(VerdictKind.CORRECTED, entry.decision());
      assertEquals(new Reviewer(reviewer), entry.reviewer());
      assertEquals(new DecisionReason(reason), entry.reason());
   }

   // S3_L'exemple corrigé est accepté et l'exemple rejeté avec son motif ne part
   // pas
   @Given("^Claire a corrigé « ([^»]+) » de « ([^»]+) » à « ([^»]+) »$")
   public void claireCorrected(String path, String example, String value) {
      submitted();
      correct(path, example, value);
   }

   @When("^Claire rejette « ([^»]+) » dans la revue avec le motif « ([^»]+) »$")
   public void claireRejects(String example, String reason) {
      submitted();
      rejectItem
            .handle(new RejectItem(PASTRY, PAYMENTS, key(example), new Reviewer("Claire"), new DecisionReason(reason)));
   }

   @When("^Claire approuve la revue$")
   public void claireApproves() {
      approveProposal.handle(new ApproveProposal(PASTRY, PAYMENTS));
   }

   @Then("^l'archive livrée porte « ([^»]+) » avec « ([^»]+) » à « ([^»]+) » et pas « ([^»]+) »$")
   public void theDeliveredArchiveHolds(String kept, String path, String value, String rejected) {
      List<String> delivered = new String(
            downloadArchive.handle(new DownloadExamplesArchive(PASTRY, PAYMENTS)).content(), StandardCharsets.UTF_8)
            .lines().toList();
      assertEquals(List.of(LineExamples.line(key(kept), path, value)), delivered);
      assertTrue(delivered.stream().noneMatch(line -> line.contains(rejected)));
   }

   @Then("^le journal de la revue garde le rejet de (\\w+) sur « ([^»]+) » avec le motif « ([^»]+) »$")
   public void theJournalKeepsTheRejection(String reviewer, String example, String reason) {
      DecisionEntry entry = latestEntry(example);
      assertEquals(VerdictKind.REJECTED, entry.decision());
      assertEquals(new Reviewer(reviewer), entry.reviewer());
      assertEquals(new DecisionReason(reason), entry.reason());
      assertEquals(Decision.REJECTED, item(example).decision());
   }

   // S4_Une valeur que l'exemple ne porte pas ne se corrige pas
   @Then("^la correction est refusée : « ([^»]+) » ne porte pas « ([^»]+) »$")
   public void theCorrectionIsRefused(String example, String path) {
      CorrectedValueNotTraced refused = assertInstanceOf(CorrectedValueNotTraced.class, refusal);
      assertEquals(path, refused.path());
      assertTrue(item(example).values().stream().noneMatch(value -> value.origin().equals(REVIEWER_ORIGIN)));
   }

   @Then("^le journal de la revue ne garde aucune décision$")
   public void theJournalKeepsNoDecision() {
      assertEquals(List.of(), listDecisions.handle(ListDecisions.on(PAYMENTS, PASTRY)).entries());
   }

   // S5_Un exemple accepté puis corrigé attend de nouveau une décision
   @Given("^Claire a accepté « ([^»]+) »$")
   public void claireAccepted(String example) {
      claireAccepts(example);
   }

   private void correct(String path, String example, String value) {
      correctItem.handle(
            new CorrectItem(PASTRY, PAYMENTS, key(example), new Reviewer("Claire"), new Correction(path, value)));
   }

   private void submitted() {
      if (submitted) {
         return;
      }
      submitted = true;
      String version = api.substring(api.lastIndexOf(' ') + 1);
      String name = api.substring(0, api.lastIndexOf(' '));
      String lines = proposed.entrySet().stream()
            .flatMap(example -> example.getValue().stream()
                  .map(value -> LineExamples.line(key(example.getKey()), value.path(), value.value())))
            .collect(Collectors.joining("\n"));
      submitProposal.handle(new SubmitProposal(PASTRY.value(), PAYMENTS, name, version, PASTRY.value(),
            List.of(new SubmittedFile("examples/" + PASTRY.value() + ".examples.yaml", lines)),
            proposed
                  .entrySet().stream().map(example -> new ReviewItemDraft(key(example.getKey()).operation(),
                        example.getKey(), "boundary-values", Optional.empty(), example.getValue(), List.of()))
                  .toList()));
   }

   private ProposalReview retrieve() {
      return retrieveProposal.handle(new RetrieveProposal(PASTRY, PAYMENTS));
   }

   private ProposalReview.Item item(String example) {
      return retrieve().items().stream().filter(item -> item.key().equals(key(example))).findFirst().orElseThrow();
   }

   private DecisionEntry latestEntry(String example) {
      List<DecisionEntry> entries = listDecisions.handle(ListDecisions.on(PAYMENTS, PASTRY)).entries().stream()
            .filter(entry -> entry.item().equals(key(example))).toList();
      assertNotNull(entries.isEmpty() ? null : entries.get(0), "le journal garde une décision sur " + example);
      return entries.get(0);
   }

   private static ReviewItemKey key(String example) {
      String operation = example.equals("Price at minimum") ? "PATCH /pastries/{name}" : "GET /pastries/{name}";
      return new ReviewItemKey(new OperationKey(operation), new ItemName(example));
   }

   private static Instant instant(String date, String time) {
      return Instant.parse(date + "T" + time + ":00Z");
   }
}
