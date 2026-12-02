package io.github.qa.foundry.application.feature.decisionjournal;

import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.query.DecisionEntry;
import io.github.qa.foundry.application.proposal.query.DecisionHistory;
import io.github.qa.foundry.application.proposal.query.ListDecisions;
import io.github.qa.foundry.application.proposal.query.ListDecisionsHandler;
import io.github.qa.foundry.domain.proposal.ArchiveName;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.VerdictKind;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchive;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import java.nio.charset.StandardCharsets;
import java.time.Instant;
import java.util.stream.Collectors;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;

/**
 * Bindings of decision-journal.feature: every scenario enters through the use
 * cases of Proposal and decision, with an in-memory proposal store and journal
 * and a fixed clock. A proposal is named by its API and version
 * ({@code API Pastry 2.0}); its items are examples of one operation.
 */
public class DecisionJournalSteps {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final OperationKey OPERATION = new OperationKey("GET /pastry/{name}");

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryDecisionJournal journal = new InMemoryDecisionJournal();
   private final FixedDecisionClock clock = new FixedDecisionClock();
   private final SubmitProposalHandler submitProposal = new SubmitProposalHandler(proposals::save);
   private final AcceptItemHandler acceptItem = new AcceptItemHandler(proposals, proposals::save, journal, clock);
   private final RejectItemHandler rejectItem = new RejectItemHandler(proposals, proposals::save, journal, clock);
   private final ApproveProposalHandler approveProposal = new ApproveProposalHandler(proposals, proposals::save,
         DeliveryGates.gate(new LineRejectionFilter(), new ScriptedDeliveryChecks()));
   private final ListDecisionsHandler listDecisions = new ListDecisionsHandler(journal, proposals);
   private final DownloadExamplesArchiveHandler downloadArchive = new DownloadExamplesArchiveHandler(proposals,
         files -> files.stream().map(ProposedFile::content).collect(Collectors.joining("\n"))
               .getBytes(StandardCharsets.UTF_8));

   private DecisionHistory history;

   // S1_Claire voit dans le journal le rejet de Karim avec son motif
   @Given("^une proposition « ([^»]+) » dont l'exemple « ([^»]+) » est en attente$")
   public void aProposalWithAPendingExample(String proposal, String example) {
      submit(proposal, List.of(example));
   }

   @Given("^il est (\\d{2}:\\d{2}) le (\\d{4}-\\d{2}-\\d{2})$")
   public void itIs(String time, String date) {
      clock.set(instant(date, time));
   }

   @When("^Karim rejette l'exemple « ([^»]+) » avec le motif « ([^»]+) »$")
   public void karimRejects(String example, String reason) {
      reject(proposalOf("API Pastry 2.0"), example, reason);
   }

   @When("Claire consulte le journal")
   public void claireReadsTheJournal() {
      history = listDecisions.handle(ListDecisions.of(PAYMENTS));
   }

   @Then("^le journal montre que (\\w+) a rejeté l'exemple « ([^»]+) » de « ([^»]+) » à (\\d{2}:\\d{2}) le (\\d{4}-\\d{2}-\\d{2})$")
   public void theJournalShowsTheRejection(String reviewer, String example, String proposal, String time, String date) {
      DecisionEntry entry = onlyEntry();
      assertEquals(new Reviewer(reviewer), entry.reviewer());
      assertEquals(VerdictKind.REJECTED, entry.decision());
      assertEquals(proposalOf(proposal), entry.proposalId());
      assertEquals(key(example), entry.item());
      assertEquals(instant(date, time), entry.decidedAt());
   }

   @Then("^la décision porte le motif « ([^»]+) »$")
   public void theDecisionCarriesTheReason(String reason) {
      assertEquals(new DecisionReason(reason), onlyEntry().reason());
   }

   // S2_Claire filtre le journal sur une proposition livrée et voit ses 14
   // acceptations
   @Given("^une proposition « ([^»]+) » de (\\d+) exemples en attente$")
   public void aProposalOfPendingExamples(String proposal, int count) {
      submit(proposal, examples(count));
   }

   @Given("^une autre proposition « ([^»]+) » dont Karim a rejeté l'exemple « ([^»]+) »$")
   public void anotherProposalKarimRejectedAnExampleOf(String proposal, String example) {
      submit(proposal, List.of(example));
      reject(proposalOf(proposal), example, "doublon");
   }

   @When("^Claire accepte les (\\d+) exemples de « ([^»]+) »$")
   public void claireAcceptsTheExamples(int count, String proposal) {
      examples(count).forEach(example -> acceptItem
            .handle(new AcceptItem(proposalOf(proposal), PAYMENTS, key(example), new Reviewer("Claire"))));
   }

   @When("^Claire approuve la proposition « ([^»]+) »$")
   public void claireApproves(String proposal) {
      approveProposal.handle(new ApproveProposal(proposalOf(proposal), PAYMENTS));
   }

   @When("^Claire filtre le journal sur la proposition « ([^»]+) »$")
   public void claireFiltersTheJournalOn(String proposal) {
      history = listDecisions.handle(ListDecisions.on(PAYMENTS, proposalOf(proposal)));
   }

   @Then("^le journal montre (\\d+) acceptations de (\\w+) à (\\d{2}:\\d{2}) le (\\d{4}-\\d{2}-\\d{2})$")
   public void theJournalShowsAcceptations(int count, String reviewer, String time, String date) {
      assertNotNull(history, "le journal est consulté");
      List<DecisionEntry> entries = history.entries();
      assertEquals(count, entries.size());
      assertTrue(
            entries.stream().allMatch(entry -> entry.decision() == VerdictKind.ACCEPTED
                  && entry.reviewer().equals(new Reviewer(reviewer)) && entry.decidedAt().equals(instant(date, time))),
            "chaque entrée est une acceptation de " + reviewer + ": " + entries);
      assertEquals(examples(count).stream().map(DecisionJournalSteps::key).sorted(byName()).toList(),
            entries.stream().map(DecisionEntry::item).sorted(byName()).toList());
   }

   @Then("^chacune pointe vers la livraison « ([^»]+) »$")
   public void eachPointsToTheDelivery(String archive) {
      assertNotNull(history, "le journal est consulté");
      assertTrue(
            history.entries().stream()
                  .allMatch(entry -> entry.delivery().equals(Optional.of(new ArchiveName(archive)))),
            "chaque décision pointe vers " + archive + ": " + history.entries());
   }

   // S3_Le journal n'invente aucune entrée pour une proposition sans décision
   @Then("^aucune entrée n'apparaît pour la proposition « ([^»]+) »$")
   public void noEntryForTheProposal(String proposal) {
      assertNotNull(history, "le journal est consulté");
      assertEquals(1, history.entries().size(), "le journal tient la décision de l'autre proposition");
      assertTrue(history.entries().stream().noneMatch(entry -> entry.proposalId().equals(proposalOf(proposal))));
      assertEquals(List.of(), listDecisions.handle(ListDecisions.on(PAYMENTS, proposalOf(proposal))).entries());
   }

   // S4_Un exemple rejeté ne part pas dans l'archive livrée
   @Given("^une proposition « ([^»]+) » dont les exemples « ([^»]+) » et « ([^»]+) » sont en attente$")
   public void aProposalWithTwoPendingExamples(String proposal, String first, String second) {
      submit(proposal, List.of(first, second));
   }

   @When("^Claire accepte l'exemple « ([^»]+) » de « ([^»]+) »$")
   public void claireAcceptsTheExample(String example, String proposal) {
      acceptItem.handle(new AcceptItem(proposalOf(proposal), PAYMENTS, key(example), new Reviewer("Claire")));
   }

   @Then("^l'archive livrée de « ([^»]+) » contient l'exemple « ([^»]+) » et pas l'exemple « ([^»]+) »$")
   public void theDeliveredArchiveHoldsOnly(String proposal, String kept, String rejected) {
      List<String> delivered = new String(
            downloadArchive.handle(new DownloadExamplesArchive(proposalOf(proposal), PAYMENTS)).content(),
            StandardCharsets.UTF_8).lines().toList();
      assertEquals(List.of(LineRejectionFilter.line(key(kept))), delivered);
      assertTrue(delivered.stream().noneMatch(LineRejectionFilter.line(key(rejected))::equals));
   }

   private void submit(String proposal, List<String> examples) {
      String version = proposal.substring(proposal.lastIndexOf(' ') + 1);
      String api = proposal.substring(0, proposal.lastIndexOf(' '));
      String stem = proposalOf(proposal).value();
      submitProposal.handle(new SubmitProposal(stem, PAYMENTS, api, version, stem,
            List.of(new SubmittedFile("examples/" + stem + ".examples.yaml",
                  examples.stream().map(example -> LineRejectionFilter.line(key(example)))
                        .collect(Collectors.joining("\n")))),
            examples.stream().map(example -> new ReviewItemDraft(OPERATION, example, "boundary-values")).toList()));
   }

   private void reject(ProposalId proposal, String example, String reason) {
      rejectItem.handle(
            new RejectItem(proposal, PAYMENTS, key(example), new Reviewer("Karim"), new DecisionReason(reason)));
   }

   private DecisionEntry onlyEntry() {
      assertNotNull(history, "le journal est consulté");
      assertEquals(1, history.entries().size(), "une décision au journal: " + history.entries());
      return history.entries().get(0);
   }

   /** {@code API Pastry 2.0} is the proposal {@code api-pastry-2.0}. */
   private static ProposalId proposalOf(String proposal) {
      return new ProposalId(proposal.toLowerCase().replace(' ', '-'));
   }

   private static ReviewItemKey key(String example) {
      return new ReviewItemKey(OPERATION, new ItemName(example));
   }

   private static List<String> examples(int count) {
      return IntStream.rangeClosed(1, count).mapToObj(rank -> "exemple " + rank).toList();
   }

   private static Comparator<ReviewItemKey> byName() {
      return Comparator.comparing(key -> key.itemName().value());
   }

   private static Instant instant(String date, String time) {
      return Instant.parse(date + "T" + time + ":00Z");
   }
}
