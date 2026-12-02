package io.github.qa.foundry.application.feature.deliverypreview;

import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.CheckDelivery;
import io.github.qa.foundry.application.proposal.api.CheckDeliveryHandler;
import io.github.qa.foundry.application.proposal.api.CheckIssue;
import io.github.qa.foundry.application.proposal.api.CheckVerdict;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescription;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchive;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescription;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.PreviewDelivery;
import io.github.qa.foundry.application.proposal.query.PreviewDeliveryHandler;
import io.github.qa.foundry.application.proposal.query.PullRequestDescription;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.proposal.ArchiveUnavailable;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.IntStream;

/**
 * Bindings of delivery-preview.feature: every scenario enters through the use
 * cases of Proposal and decision (PreviewDelivery, ApproveProposal,
 * CheckDelivery, PreparePullRequestDescription, EditPullRequestDescription),
 * with an in-memory proposal store, a recording unit of work and archive
 * writer, and the scripted double of the gateway DeliveryChecks. The real
 * checks are proven on reference invalid files by ParsedDeliveryChecksTest and
 * end to end by DeliveryChecksApiIT.
 */
public class DeliveryPreviewSteps {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-21");
   private static final RejectionFilter KEEP_FILES = DeliveryGates.KEEP_FILES;
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final String EXAMPLES_FILE = "examples/api-pastry-2.0.examples.yaml";
   private static final SubmittedFile PASTRY_CONTRACT = new SubmittedFile("api-pastry-2.0.yaml",
         "openapi: 3.0.3\ninfo:\n  title: API Pastry\n  version: \"2.0\"\npaths: {}\n");
   private static final Map<String, DeliveryCheck> CHECKS = Map.of("OpenAPI valide", DeliveryCheck.OPENAPI_VALID,
         "APIExamples valides contre v1alpha1", DeliveryCheck.API_EXAMPLES_VALID, "clés d'opération conformes",
         DeliveryCheck.OPERATION_KEYS_CONFORM, "absence de secret", DeliveryCheck.NO_SECRET, "fichier IA signalé",
         DeliveryCheck.AI_FILE_FLAGGED);
   private static final Map<String, Severity> SEVERITIES = Map.of("cassant", Severity.BREAKING, "Cassant",
         Severity.BREAKING, "compatible", Severity.COMPATIBLE, "Compatible", Severity.COMPATIBLE);
   private static final Map<Severity, String> SEVERITY_TEXTS = Map.of(Severity.BREAKING, "breaking",
         Severity.COMPATIBLE, "compatible");

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final List<String> committed = new ArrayList<>();
   private final List<String> packed = new ArrayList<>();
   private final UnitOfWork unitOfWork = proposal -> {
      committed.add("committed");
      proposals.save(proposal);
   };
   private final ArchiveWriter archiveWriter = files -> {
      packed.addAll(files.paths());
      return new byte[0];
   };
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
   private final SubmitProposalHandler submitProposal = new SubmitProposalHandler(unitOfWork);
   private final AcceptItemHandler acceptItem = new AcceptItemHandler(proposals, unitOfWork,
         new InMemoryDecisionJournal(), new FixedDecisionClock());
   // payments-team writes its pull requests in French (prLanguage: fr).
   private final DeliveryGate gate = DeliveryGates.gate(KEEP_FILES, Language.FRENCH, checks);
   private final ApproveProposalHandler approveProposal = new ApproveProposalHandler(proposals, unitOfWork, gate);
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);
   private final PreviewDeliveryHandler previewDelivery = new PreviewDeliveryHandler(proposals, gate);
   private final CheckDeliveryHandler checkDelivery = new CheckDeliveryHandler(proposals, gate);
   private final DownloadExamplesArchiveHandler downloadArchive = new DownloadExamplesArchiveHandler(proposals,
         archiveWriter);
   private final PreparePullRequestDescriptionHandler prepareDescription = new PreparePullRequestDescriptionHandler(
         proposals, DeliveryGates.descriptions(teamSpace -> Language.FRENCH));
   private final EditPullRequestDescriptionHandler editDescription = new EditPullRequestDescriptionHandler(proposals,
         unitOfWork);

   private List<String> fileLines = List.of();
   private List<ReviewItemDraft> drafts = List.of();
   private DeliveryPreview preview;
   private DeliveryBlocked refusal;
   private PullRequestDescription description;
   private int commitsBeforePreview;

   // S1_Claire voit les fichiers, le diff, la raison et l'algorithme de chaque
   // changement
   @Given("^une génération terminée pour « ([^»]+) » qui ajoute le fichier « ([^»]+) » de (\\d+) lignes avec les exemples :$")
   public void aFinishedGeneration(String api, String path, int lineCount, DataTable examples) {
      fileLines = IntStream.rangeClosed(1, lineCount).mapToObj(line -> "# ligne " + line + " de " + api).toList();
      drafts = examples.asMaps().stream().map(row -> new ReviewItemDraft(new OperationKey(row.get("opération")),
            row.get("exemple"), row.get("technique"), Optional.of(algorithm(row.get("algorithme"))))).toList();
      submit(path, String.join("\n", fileLines) + "\n");
   }

   @When("Claire ouvre la prévisualisation")
   public void claireOpensThePreview() {
      preview = previewDelivery.handle(new PreviewDelivery(PROPOSAL, PAYMENTS));
   }

   @Then("^elle voit le fichier « ([^»]+) » avec (\\d+) lignes ajoutées et (\\d+) ligne retirée$")
   public void sheSeesTheFile(String path, int added, int removed) {
      assertNotNull(preview, "la prévisualisation est ouverte");
      assertEquals(List.of(path), preview.files().stream().map(DeliveryPreview.FilePreview::path).toList());
      assertEquals(added, preview.files().get(0).addedLines());
      assertEquals(removed, preview.files().get(0).removedLines());
   }

   @Then("^le diff du fichier sélectionné montre ses (\\d+) lignes ajoutées$")
   public void theDiffShowsItsAddedLines(int added) {
      assertNotNull(preview, "la prévisualisation est ouverte");
      List<DeliveryPreview.DiffLine> diff = preview.files().get(0).diff();
      assertEquals(added, diff.size());
      assertTrue(diff.stream().allMatch(line -> line.kind() == DeliveryPreview.LineKind.ADDED), diff.toString());
      assertEquals(fileLines, diff.stream().map(DeliveryPreview.DiffLine::text).toList());
   }

   @Then("^chaque changement montre sa raison et l'algorithme qui l'a produit avec sa version :$")
   public void eachChangeShowsItsReasonAndAlgorithm(DataTable changes) {
      assertNotNull(preview, "la prévisualisation est ouverte");
      List<String> expected = changes.asMaps().stream().map(row -> row.get("opération") + " · " + row.get("exemple")
            + " · " + row.get("raison") + " · " + row.get("algorithme")).toList();
      assertEquals(expected,
            preview.changes().stream()
                  .map(change -> change.item().operation().value() + " · " + change.item().itemName().value() + " · "
                        + change.reason() + " · " + change.algorithm().map(AlgorithmRef::text).orElse("—"))
                  .toList());
   }

   // S2_Claire est bloquée quand un fichier APIExamples contient une propriété
   // inconnue
   @Given("^une proposition relue dont le fichier APIExamples « ([^»]+) » contient la propriété inconnue « ([^»]+) » à sa racine$")
   public void aReviewedProposalWithAnUnknownProperty(String path, String property) {
      String content = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n" + property
            + ": relu par Claire\nmetadata:\n  name: API Pastry\n  version: \"2.0\"\noperations: {}\n";
      // The schema check of the real gateway reports the property it does not know.
      checks.finds(DeliveryCheck.API_EXAMPLES_VALID, new CheckFinding(FindingReason.UNKNOWN_PROPERTY, path, property));
      drafts = List.of(new ReviewItemDraft(new OperationKey("GET /pastry"), "nominal", "nominal"));
      submit(path, content);
      acceptEveryItem();
   }

   @When("Claire tente de livrer")
   public void claireTriesToDeliver() {
      try {
         approveProposal.handle(new ApproveProposal(PROPOSAL, PAYMENTS));
      } catch (DeliveryBlocked blocked) {
         refusal = blocked;
      }
   }

   @Then("^le contrôle en échec « ([^»]+) » est nommé avec la propriété fautive « ([^»]+) »$")
   public void theFailedCheckIsNamedWithTheProperty(String check, String property) {
      assertNotNull(refusal, "la livraison est refusée par un contrôle");
      assertEquals(List.of(CHECKS.get(check)), refusal.failed().stream().map(result -> result.check()).toList());
      assertEquals(List.of(property), refusal.failed().get(0).findings().stream().map(CheckFinding::detail).toList());
      DeliveryVerdict verdict = checkDelivery.handle(new CheckDelivery(PROPOSAL.value(), PAYMENTS));
      List<CheckVerdict> failed = verdict.checks().stream().filter(result -> result.outcome().equals("failed"))
            .toList();
      assertEquals(List.of(CHECKS.get(check).code()), failed.stream().map(CheckVerdict::check).toList());
      assertEquals(List.of(new CheckIssue("UnknownProperty", EXAMPLES_FILE, property)), failed.get(0).findings());
   }

   @Then("la livraison est bloquée")
   public void theDeliveryIsBlocked() {
      assertFalse(checkDelivery.handle(new CheckDelivery(PROPOSAL.value(), PAYMENTS)).deliverable(),
            "la proposition ne peut pas sortir");
      assertFalse(retrieveProposal.handle(new RetrieveProposal(PROPOSAL, PAYMENTS)).approved(),
            "la proposition n'est pas approuvée");
      assertThrows(ArchiveUnavailable.class,
            () -> downloadArchive.handle(new DownloadExamplesArchive(PROPOSAL, PAYMENTS)));
      assertEquals(List.of(), packed, "aucune archive n'est produite");
   }

   // S3_Claire lit une description de PR groupée par gravité et la modifie
   @Given("^une proposition avec un changement cassant et trois compatibles :$")
   public void aProposalWithOneBreakingAndThreeCompatibleChanges(DataTable changes) {
      drafts = changes.asMaps().stream()
            .map(row -> new ReviewItemDraft(new OperationKey(row.get("opération")), row.get("exemple"), "nominal",
                  Optional.empty(), List.of(), List.of(), Optional.empty(),
                  Optional.of(SEVERITY_TEXTS.get(SEVERITIES.get(row.get("gravité"))))))
            .toList();
      submit(EXAMPLES_FILE, "kind: APIExamples\n");
   }

   @When("Claire ouvre la description de PR")
   public void claireOpensThePullRequestDescription() {
      description = prepareDescription.handle(new PreparePullRequestDescription(PROPOSAL, PAYMENTS));
   }

   @Then("^les changements sont groupés en « (\\w+) \\((\\d+)\\) » et « (\\w+) \\((\\d+)\\) »$")
   public void theChangesAreGroupedBySeverity(String first, int firstCount, String second, int secondCount) {
      assertNotNull(description, "la description de PR est ouverte");
      assertEquals(List.of(SEVERITIES.get(first) + " " + firstCount, SEVERITIES.get(second) + " " + secondCount),
            description.groups().stream().map(group -> group.severity() + " " + group.changes().size()).toList());
      assertTrue(description.text().body().value().contains("\n## " + first + " (" + firstCount + ")\n"));
      assertTrue(description.text().body().value().contains("\n## " + second + " (" + secondCount + ")\n"));
   }

   @Then("^le changement cassant « ([^»]+) » a son lien de revue$")
   public void theBreakingChangeHasItsReviewLink(String operation) {
      assertNotNull(description, "la description de PR est ouverte");
      ReviewItemKey breaking = new ReviewItemKey(new OperationKey(operation), new ItemName("nominal"));
      assertEquals(List.of(breaking),
            description.groups().stream().filter(group -> group.severity() == Severity.BREAKING)
                  .flatMap(group -> group.changes().stream()).toList());
      assertTrue(
            description.text().body().value()
                  .contains("](" + DeliveryGates.REVIEW_PAGE.linkTo(PROPOSAL, breaking) + ")"),
            description.text().body().value());
   }

   @Then("la description est modifiable avant validation")
   public void theDescriptionCanBeEditedBeforeApproval() {
      editDescription.handle(new EditPullRequestDescription(PROPOSAL, PAYMENTS, "foundry: exemples API Pastry 2.0",
            "Relu par Claire : un changement cassant, trois compatibles."));

      PullRequestDescription edited = prepareDescription.handle(new PreparePullRequestDescription(PROPOSAL, PAYMENTS));
      assertEquals(new PullRequestText("foundry: exemples API Pastry 2.0",
            "Relu par Claire : un changement cassant, trois compatibles."), edited.text());
      assertTrue(edited.edited());
   }

   // S4_Claire quitte la prévisualisation sans valider et rien n'est produit
   @Given("^une prévisualisation ouverte sur une proposition relue de « ([^»]+) »$")
   public void aPreviewOpenOnAReviewedProposal(String api) {
      drafts = List.of(new ReviewItemDraft(new OperationKey("GET /pastry"), "nominal", "nominal"));
      submit(EXAMPLES_FILE, "kind: APIExamples\nmetadata:\n  name: " + api + "\n");
      acceptEveryItem();
      commitsBeforePreview = committed.size();
      preview = previewDelivery.handle(new PreviewDelivery(PROPOSAL, PAYMENTS));
   }

   @When("Claire quitte sans valider")
   public void claireLeavesWithoutApproving() {
      // Leaving the preview calls no use case: nothing is approved.
   }

   @Then("aucun fichier, aucune branche ni aucune archive n'est produit")
   public void nothingIsProduced() {
      assertNotNull(preview, "la prévisualisation est ouverte");
      assertEquals(List.of(EXAMPLES_FILE), preview.files().stream().map(DeliveryPreview.FilePreview::path).toList(),
            "la prévisualisation montrait le fichier qui aurait pu sortir");
      assertEquals(commitsBeforePreview, committed.size(), "la prévisualisation n'enregistre rien");
      assertFalse(retrieveProposal.handle(new RetrieveProposal(PROPOSAL, PAYMENTS)).approved(),
            "rien n'est validé, donc rien ne peut sortir");
      assertThrows(ArchiveUnavailable.class,
            () -> downloadArchive.handle(new DownloadExamplesArchive(PROPOSAL, PAYMENTS)));
      assertEquals(List.of(), packed, "aucune archive n'est produite");
   }

   private void submit(String path, String content) {
      submitProposal.handle(new SubmitProposal(PROPOSAL.value(), PAYMENTS, "API Pastry", "2.0", "api-pastry-2.0",
            List.of(new SubmittedFile(path, content)), drafts, List.of(), List.of(), List.of(),
            Optional.of(PASTRY_CONTRACT)));
   }

   private void acceptEveryItem() {
      drafts.forEach(draft -> acceptItem.handle(new AcceptItem(PROPOSAL, PAYMENTS,
            new ReviewItemKey(draft.operation(), new ItemName(draft.itemName())), new Reviewer("Claire"))));
   }

   private static AlgorithmRef algorithm(String text) {
      String[] identifierAndVersion = text.split(" v");
      return new AlgorithmRef(identifierAndVersion[0], Integer.parseInt(identifierAndVersion[1]));
   }
}
