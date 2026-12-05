package io.github.qa.foundry.application.feature.openproposals;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotNull;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.decisionjournal.LineRejectionFilter;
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
import io.github.qa.foundry.application.proposal.query.OpenProposalsSummary;
import io.github.qa.foundry.application.proposal.query.SummarizeOpenProposals;
import io.github.qa.foundry.application.proposal.query.SummarizeOpenProposalsHandler;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of open-proposals.feature: the scenarios enter through the query
 * {@code SummarizeOpenProposals} of Proposal and decision, with an in-memory
 * proposal store. A proposal is named by its API and version
 * ({@code API Pastry 2.0}); its examples are items of one operation, each
 * tracing the same number of values.
 */
public class OpenProposalsSteps {
   private static final OperationKey OPERATION = new OperationKey("GET /orders/{id}");

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final SubmitProposalHandler submitProposal = new SubmitProposalHandler(proposals::save);
   private final AcceptItemHandler acceptItem = new AcceptItemHandler(proposals, proposals::save,
         new InMemoryDecisionJournal(), new FixedDecisionClock());
   private final ApproveProposalHandler approveProposal = new ApproveProposalHandler(proposals, proposals::save,
         DeliveryGates.gate(new LineRejectionFilter(), new ScriptedDeliveryChecks()));
   private final SummarizeOpenProposalsHandler summarize = new SummarizeOpenProposalsHandler(proposals);

   private OpenProposalsSummary summary;

   // S1_Claire voit les exemples en attente de toutes les propositions ouvertes
   // de son espace
   @Given("^l'espace « ([^»]+) » tient la proposition ouverte « ([^»]+) » de (\\d+) exemples à (\\d+) valeurs dont (\\d+) accepté$")
   public void anOpenProposalWithAcceptedExamples(String space, String proposal, int examples, int values,
         int accepted) {
      submit(space, proposal, examples, values);
      IntStream.range(0, accepted).forEach(index -> accept(space, proposal, index));
   }

   @Given("^l'espace « ([^»]+) » tient la proposition ouverte « ([^»]+) » de (\\d+) exemples à (\\d+) valeurs$")
   public void anOpenProposal(String space, String proposal, int examples, int values) {
      submit(space, proposal, examples, values);
   }

   @Given("^l'espace « ([^»]+) » tient la proposition ouverte « ([^»]+) » de (\\d+) exemples à (\\d+) valeurs dont (\\d+) par l'IA$")
   public void anOpenProposalWithAiValues(String space, String proposal, int examples, int values, int byAi) {
      submit(space, proposal, examples, values, byAi);
   }

   @Given("^l'espace « ([^»]+) » tient la proposition approuvée « ([^»]+) » de (\\d+) exemples à (\\d+) valeurs dont (\\d+) par l'IA$")
   public void anApprovedProposalWithAiValues(String space, String proposal, int examples, int values, int byAi) {
      submit(space, proposal, examples, values, byAi);
      IntStream.range(0, examples).forEach(index -> accept(space, proposal, index));
      approveProposal.handle(new ApproveProposal(proposalOf(proposal), new TeamSpaceId(space)));
   }

   @Given("^l'espace « ([^»]+) » tient la proposition approuvée « ([^»]+) » de (\\d+) exemples à (\\d+) valeurs$")
   public void anApprovedProposal(String space, String proposal, int examples, int values) {
      submit(space, proposal, examples, values);
      IntStream.range(0, examples).forEach(index -> accept(space, proposal, index));
      approveProposal.handle(new ApproveProposal(proposalOf(proposal), new TeamSpaceId(space)));
   }

   @When("^Claire ouvre la vue d'ensemble de l'espace « ([^»]+) »$")
   public void claireOpensTheOverviewOf(String space) {
      summary = summarize.handle(new SummarizeOpenProposals(new TeamSpaceId(space)));
   }

   @Then("^la vue d'ensemble compte (\\d+) exemples à revoir dans (\\d+) propositions ouvertes$")
   public void theOverviewCounts(int pending, int open) {
      assertNotNull(summary, "la vue d'ensemble est ouverte");
      assertEquals(pending, summary.pendingItems(), "exemples à revoir");
      assertEquals(open, summary.openProposals(), "propositions ouvertes");
   }

   @Then("^elle compte (\\d+) valeurs posées dans ces propositions$")
   public void itCountsTheValues(int values) {
      assertNotNull(summary, "la vue d'ensemble est ouverte");
      assertEquals(values, summary.values());
   }

   @Then("^elle compte (\\d+) valeurs posées par l'IA$")
   public void itCountsTheAiValues(int aiValues) {
      assertNotNull(summary, "la vue d'ensemble est ouverte");
      assertEquals(aiValues, summary.aiValues());
   }

   private void submit(String space, String proposal, int examples, int values) {
      submit(space, proposal, examples, values, 0);
   }

   private void submit(String space, String proposal, int examples, int values, int byAi) {
      String version = proposal.substring(proposal.lastIndexOf(' ') + 1);
      String api = proposal.substring(0, proposal.lastIndexOf(' '));
      String stem = proposalOf(proposal).value();
      submitProposal
            .handle(
                  new SubmitProposal(stem, new TeamSpaceId(space), api, version, stem,
                        List.of(
                              new SubmittedFile("examples/" + stem + ".examples.yaml",
                                    IntStream.range(0, examples).mapToObj(index -> LineRejectionFilter.line(key(index)))
                                          .collect(Collectors.joining("\n")))),
                        IntStream.range(0, examples).mapToObj(index -> new ReviewItemDraft(OPERATION, name(index),
                              "nominal", Optional.empty(), values(values, byAi), List.of())).toList()));
   }

   private void accept(String space, String proposal, int index) {
      acceptItem
            .handle(new AcceptItem(proposalOf(proposal), new TeamSpaceId(space), key(index), new Reviewer("Claire")));
   }

   private static List<ValueDraft> values(int count, int byAi) {
      return IntStream.range(0, count).mapToObj(index -> new ValueDraft("response.body.field" + index, "\"value\"",
            index < byAi ? "ai openai gpt-4o-mini" : "generators.format v1")).toList();
   }

   private static ProposalId proposalOf(String proposal) {
      return new ProposalId(proposal.toLowerCase().replace(' ', '-'));
   }

   private static String name(int index) {
      return "example " + index;
   }

   private static ReviewItemKey key(int index) {
      return new ReviewItemKey(OPERATION, new ItemName(name(index)));
   }
}
