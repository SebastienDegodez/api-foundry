package io.github.qa.foundry.application.feature.proposalreview;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.CorrectItem;
import io.github.qa.foundry.application.feature.teammemory.RecordedMemoryJournal;
import io.github.qa.foundry.application.proposal.command.CorrectItemHandler;
import io.github.qa.foundry.application.teamcontext.api.RememberCorrectionHandler;
import io.github.qa.foundry.domain.teamcontext.LearnedValue;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;
import io.github.qa.foundry.application.proposal.query.ListDecisions;
import io.github.qa.foundry.application.proposal.query.ListDecisionsHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.proposal.query.ValidateEditedValue;
import io.github.qa.foundry.application.proposal.query.ValidateEditedValueHandler;
import io.github.qa.foundry.domain.proposal.ConformanceFinding;
import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.ConformanceReason;
import io.github.qa.foundry.domain.proposal.CorrectedValueOutOfContract;
import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ExampleEditing;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.ValueEdit;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.stream.Collectors;

/**
 * Bindings of example-editor.feature: the editor asks the query
 * {@code ValidateEditedValue} at each keystroke, as the Review screen does
 * (E5.5), and a correction goes through {@code CorrectItem}; the contract's
 * schema is the one the steps state ({@link ContractRules}), the examples are
 * line-based files ({@link LineExamples}).
 */
public class ExampleEditorSteps {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ProposalId PASTRY = new ProposalId("api-pastry-2.0-editor");
   private static final ReviewItemKey PRICE_AT_MINIMUM = new ReviewItemKey(new OperationKey("PATCH /pastries/{name}"),
         new ItemName("Price at minimum"));
   private static final Reviewer CLAIRE = new Reviewer("Claire");

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryDecisionJournal journal = new InMemoryDecisionJournal();
   private final FixedDecisionClock clock = new FixedDecisionClock();
   private final LineExamples examples = new LineExamples();
   private final ContractRules contract = new ContractRules();
   private final ValidateEditedValueHandler validate = new ValidateEditedValueHandler(proposals, contract);
   private final RecordedMemoryJournal memory = new RecordedMemoryJournal();
   private final CorrectItemHandler correctItem = new CorrectItemHandler(proposals, proposals::save, journal, clock,
         new ExampleEditing(contract, examples), new RememberCorrectionHandler(memory));
   private final AcceptItemHandler acceptItem = new AcceptItemHandler(proposals, proposals::save, journal, clock);
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);
   private final ListDecisionsHandler listDecisions = new ListDecisionsHandler(journal, proposals);

   private ConformanceFindings findings;

   @Given("^l'éditeur ouvre « ([^»]+) » de « ([^»]+) », en attente, avec « ([^»]+) » à « ([^»]+) », « ([^»]+) » à « ([^»]+) » et « ([^»]+) » à « ([^»]+) »$")
   public void theEditorOpens(String example, String api, String firstPath, String firstValue, String secondPath,
         String secondValue, String thirdPath, String thirdValue) {
      assertEquals(PRICE_AT_MINIMUM.itemName().value(), example);
      List<ValueDraft> values = List.of(new ValueDraft(firstPath, firstValue, "technique"),
            new ValueDraft(secondPath, secondValue, "contract"), new ValueDraft(thirdPath, thirdValue, "dictionary"));
      String lines = values.stream().map(value -> LineExamples.line(PRICE_AT_MINIMUM, value.path(), value.value()))
            .collect(Collectors.joining("\n"));
      String name = api.substring(0, api.lastIndexOf(' '));
      String version = api.substring(api.lastIndexOf(' ') + 1);
      new SubmitProposalHandler(proposals::save).handle(new SubmitProposal(PASTRY.value(), PAYMENTS, name, version,
            PASTRY.value(), List.of(new SubmittedFile("examples/" + PASTRY.value() + ".examples.yaml", lines)),
            List.of(new ReviewItemDraft(PRICE_AT_MINIMUM.operation(), example, "boundary-values", Optional.empty(),
                  values, List.of()))));
   }

   @Given("^le contrat de l'éditeur exige « ([^»]+) » et limite « ([^»]+) » à « ([^»]+) »$")
   public void theContractOfTheEditor(String requiredPath, String limitedPath, String allowed) {
      contract.require(requiredPath);
      contract.limit(limitedPath, Arrays.asList(allowed.split(", ")));
   }

   @When("^Claire saisit « ([^»]+) » dans « ([^»]+) » de l'éditeur$")
   public void claireTypes(String value, String path) {
      findings = validate
            .handle(new ValidateEditedValue(PASTRY, PAYMENTS, PRICE_AT_MINIMUM, new ValueEdit(path, value)));
   }

   @When("^Claire vide « ([^»]+) » dans l'éditeur$")
   public void claireEmpties(String path) {
      findings = validate.handle(new ValidateEditedValue(PASTRY, PAYMENTS, PRICE_AT_MINIMUM, new ValueEdit(path, "")));
   }

   @Then("^l'éditeur dit la saisie conforme au contrat$")
   public void theEditorSaysItConforms() {
      assertTrue(findings.conforms(), () -> "conforms: " + findings);
   }

   @Then("^Claire accepte « ([^»]+) » corrigé avec « ([^»]+) » à « ([^»]+) »$")
   public void claireAcceptsTheCorrectedExample(String example, String path, String value) {
      correctItem.handle(new CorrectItem(PASTRY, PAYMENTS, PRICE_AT_MINIMUM, CLAIRE, new Correction(path, value)));
      acceptItem.handle(new AcceptItem(PASTRY, PAYMENTS, PRICE_AT_MINIMUM, CLAIRE));

      ProposalReview.Item item = item();
      assertEquals(Decision.ACCEPTED, item.decision());
      assertTrue(item.values().contains(new ValueProvenance(path, value, "reviewer")),
            () -> "values: " + item.values());
      assertEquals(List.of(MemoryEntry.confirmed(LearnedValue.corrected(path, value).orElseThrow(), PASTRY.value())),
            memory.memory(PAYMENTS).entries(), "the correction teaches the team memory (E4.2)");
      assertEquals(List.of(CLAIRE.name()), memory.authors());
   }

   @Then("^l'éditeur refuse la saisie : hors de l'enum « ([^»]+) »$")
   public void theEditorRefusesOutOfEnum(String allowed) {
      assertEquals(List.of(new ConformanceFinding(ConformanceReason.OUT_OF_ENUM, allowed)), findings.findings());
   }

   @Then("^l'éditeur refuse la saisie : champ obligatoire$")
   public void theEditorRefusesARequiredField() {
      assertEquals(List.of(new ConformanceFinding(ConformanceReason.REQUIRED_FIELD, "")), findings.findings());
   }

   @Then("^la correction de « ([^»]+) » à « ([^»]+) » est refusée hors contrat : « ([^»]+) » reste en attente sans décision au journal$")
   public void theCorrectionIsRefusedOutOfContract(String path, String value, String example) {
      CorrectedValueOutOfContract refused = assertThrows(CorrectedValueOutOfContract.class, () -> correctItem
            .handle(new CorrectItem(PASTRY, PAYMENTS, PRICE_AT_MINIMUM, CLAIRE, new Correction(path, value))));
      assertEquals(path, refused.path());
      assertEquals(findings, refused.findings());
      assertEquals(Decision.PENDING, item().decision());
      assertTrue(item().values().stream().noneMatch(traced -> traced.origin().equals("reviewer")));
      assertEquals(List.of(), listDecisions.handle(ListDecisions.on(PAYMENTS, PASTRY)).entries());
      assertEquals(List.of(), memory.memory(PAYMENTS).entries(), "a refused correction teaches nothing");
      assertEquals(PRICE_AT_MINIMUM.itemName().value(), example);
      assertFalse(retrieveProposal.handle(new RetrieveProposal(PASTRY, PAYMENTS)).files().get(0).content()
            .contains(LineExamples.line(PRICE_AT_MINIMUM, path, value)), "the example keeps its value");
   }

   private ProposalReview.Item item() {
      return retrieveProposal.handle(new RetrieveProposal(PASTRY, PAYMENTS)).items().stream()
            .filter(item -> item.key().equals(PRICE_AT_MINIMUM)).findFirst().orElseThrow();
   }
}
