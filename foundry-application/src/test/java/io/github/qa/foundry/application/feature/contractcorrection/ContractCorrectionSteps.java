package io.github.qa.foundry.application.feature.contractcorrection;

import io.github.qa.foundry.application.teamcontext.AdminBindings;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.application.contract.query.OwnedAudits;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.contract.query.TeamRulesets;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAuditRuleChoicesHandler;

import static io.github.qa.foundry.application.feature.contractcorrection.CorrectedContracts.ADDRESS;
import static io.github.qa.foundry.application.feature.contractcorrection.CorrectedContracts.ADRESS;
import static io.github.qa.foundry.application.feature.contractcorrection.CorrectedContracts.ORDER_API;
import static io.github.qa.foundry.application.feature.contractcorrection.CorrectedContracts.POST_ORDERS;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.contract.api.ContractNoLongerFound;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.contract.api.FindingCorrectionView;
import io.github.qa.foundry.application.contract.command.AuditContracts;
import io.github.qa.foundry.application.contract.command.AuditContractsHandler;
import io.github.qa.foundry.application.contract.query.ContractAuditNotFound;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.proposal.api.CheckVerdict;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import io.github.qa.foundry.application.proposal.command.ContractCorrectionOutdated;
import io.github.qa.foundry.application.proposal.command.ContractNotInRepository;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.proposal.command.OpenContractCorrectionPullRequest;
import io.github.qa.foundry.application.proposal.command.PullRequestTrace;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import java.time.Instant;
import io.github.qa.foundry.application.proposal.command.OpenContractCorrectionPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.ContractCorrectionWording;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.query.ContractCorrectionPreview;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.LineKind;
import io.github.qa.foundry.application.proposal.query.PreviewContractCorrection;
import io.github.qa.foundry.application.proposal.query.PreviewContractCorrectionHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.domain.contract.AddedResponse;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.Reference;
import io.github.qa.foundry.domain.contract.ReferenceReplacement;
import io.github.qa.foundry.domain.contract.ResponseAddition;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.BaseFile;
import io.github.qa.foundry.domain.proposal.BlobId;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.List;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of contract-correction.feature: the scenarios audit the contracts of
 * payments-team with {@code AuditContracts}, then enter through
 * {@code PreviewContractCorrection} and
 * {@code OpenContractCorrectionPullRequest} of Proposal and decision, wired to
 * Contract governance's {@code CorrectContract}, Test design's
 * {@code RetrieveTeamContract} and Team context's published queries as the
 * composition root wires them; every gateway is the in-memory
 * {@link CorrectionSources}. Scenario names start with their number (S1_, S2_)
 * so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class ContractCorrectionSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS_TEAM = new TeamSpaceId("claims-team");
   private static final RepositoryName ORDER_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final String FILE = "openapi.yaml";
   /**
    * A schema whose example tokens are the contract's own: a jwt.io sample and
    * AWS's documentation key, a {@code password} property on its own line.
    */
   private static final String LOGIN = """

             Login:
               type: object
               properties:
                 password:
                   type: string
                 token:
                   type: string
                   example: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c
                 accessKey:
                   type: string
                   example: AKIAIOSFODNN7EXAMPLE
         """;
   private static final ContractLocation LOCATION = ContractLocation.of(Forge.GITHUB, ORDER_REPOSITORY.value(), "main",
         FILE);
   private static final Reviewer INES = new Reviewer("ines");
   private static final Reviewer KARIM = new Reviewer("karim");

   private final CorrectionSources sources = new CorrectionSources();
   private final RetrieveDeclaredContractFilesHandler declaredFiles = new RetrieveDeclaredContractFilesHandler(sources);
   private final AuditContractsHandler auditContracts = new AuditContractsHandler(
         new ListTeamContractsHandler(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), sources,
               declaredFiles, new RepositoryDeclaration(sources), sources, sources),
         sources, new TeamRulesets(new RetrieveAuditRuleChoicesHandler(teamSpace -> Optional.empty())), sources,
         sources,
         new OwnedAudits(sources, new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
               new RetrieveDeclaredContractFilesHandler(sources),
               new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));
   private final CorrectContractHandler correctContract = new CorrectContractHandler(
         new RetrieveContractAuditHandler(
               new OwnedAudits(sources, new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
                     new RetrieveDeclaredContractFilesHandler(sources),
                     new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT))),
         new RetrieveTeamContractHandler(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
               sources, declaredFiles, new RepositoryDeclaration(sources), sources),
         sources, sources);
   private final ContractCorrectionWording wording = new PlainWording();
   private final ClassifyCompatibilityHandler classify = new ClassifyCompatibilityHandler(sources);
   private final PreviewContractCorrectionHandler preview = new PreviewContractCorrectionHandler(correctContract,
         classify, AdminBindings.declaredAndBound(sources), teamSpace -> Language.ENGLISH, wording, this::checked);
   private final InMemoryDecisionJournal journal = new InMemoryDecisionJournal();
   private final OpenContractCorrectionPullRequestHandler openPullRequest = new OpenContractCorrectionPullRequestHandler(
         correctContract, classify, AdminBindings.declaredAndBound(sources), teamSpace -> Language.ENGLISH, wording,
         sources, this::checked, new PullRequestTrace(journal, Instant::now));

   private final ScriptedDeliveryChecks deliveryChecks = new ScriptedDeliveryChecks();

   private DeliveryCandidate checkedCandidate;
   private OpenedPullRequest opened;
   private String original;
   private ContractCorrectionPreview previewed;
   private List<?> readBeforeKarim;
   private RuntimeException refusal;

   @Given("Order API 1.3 dans « openapi.yaml » du dépôt payments\\/order-api de payments-team, dont seule la ligne 24 référence « #\\/components\\/schemas\\/Adress » alors que le contrat déclare « Address »")
   public void aContractWhoseReferenceOnlyIsWrong() {
      inTheRepository(CorrectedContracts.withTheReferenceOnly(), CorrectedContracts.outline(0, ADRESS, true));
   }

   @Given("Order API 1.3 dans « openapi.yaml » du dépôt payments\\/order-api de payments-team, commentée, dont la création de commande ne déclare aucune réponse 4xx")
   public void aCommentedContractWithoutErrorResponse() {
      inTheRepository(CorrectedContracts.withoutErrorResponse(), CorrectedContracts.outline(0, ADDRESS, false));
   }

   @Given("Order API 1.3 dans « openapi.yaml » du dépôt payments\\/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx")
   public void theReferenceContract() {
      inTheRepository(CorrectedContracts.withBothDefects(), CorrectedContracts.outline(0, ADRESS, false));
   }

   @Given("Order API 1.3 dans « openapi.yaml » du dépôt payments\\/order-api de payments-team, avec la référence mal orthographiée, la création de commande sans réponse 4xx et un schéma Login dont la propriété « password » montre en exemple un jeton JWT et une clé AWS de documentation")
   public void aContractWithExampleTokens() {
      inTheRepository(CorrectedContracts.withBothDefects().stripTrailing() + LOGIN,
            CorrectedContracts.outline(0, ADRESS, false));
      sources.revise(original, CorrectedContracts.corrected().stripTrailing() + LOGIN);
   }

   @Given("Order API 1.3 importée dans Microcks, dont la référence « #\\/components\\/schemas\\/Parcel » ne ressemble à aucun schéma déclaré, avec un exemple absent et un nommage incohérent")
   public void aMicrocksContractFoundryCannotFullyCorrect() {
      original = CorrectedContracts.PARCEL_API;
      sources.importApi(ORDER_API, "Order API-1.3.yaml", original, CorrectedContracts.parcelApi());
      sources.revise(original, original + " (400 ajoutée)");
   }

   @Given("Order API 1.3 importée dans Microcks, avec la référence mal orthographiée")
   public void theReferenceContractInMicrocks() {
      original = CorrectedContracts.withBothDefects();
      sources.importApi(ORDER_API, "Order API-1.3.yaml", original, CorrectedContracts.outline(0, ADRESS, false));
      sources.revise(original, CorrectedContracts.corrected());
   }

   @Given("l'audit des contrats de payments-team")
   public void theAuditOfPaymentsTeam() {
      auditContracts.handle(new AuditContracts(PAYMENTS_TEAM));
   }

   @Given("deux lignes ajoutées en tête de « openapi.yaml » depuis l'audit")
   public void twoLinesAddedSinceTheAudit() {
      sources.commit(LOCATION, CorrectedContracts.shifted(), CorrectedContracts.outline(2, ADRESS, false));
   }

   @Given("la configuration de payments-team qui n'autorise plus le dépôt payments\\/order-api")
   public void theRepositoryIsNoLongerAllowed() {
      sources.disallow(PAYMENTS_TEAM);
   }

   @Given("« openapi.yaml » supprimé du dépôt depuis l'audit")
   public void theFileIsDeletedSinceTheAudit() {
      sources.delete(LOCATION);
   }

   @When("Inès demande la correction de « {}»")
   public void inesAsksForTheCorrectionOf(String contract) {
      try {
         previewed = preview.handle(new PreviewContractCorrection(PAYMENTS_TEAM, contract.strip(), INES));
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   @Given("Inès a prévisualisé la correction de « {}»")
   public void inesPreviewedTheCorrectionOf(String contract) {
      inesAsksForTheCorrectionOf(contract);
   }

   @Given("une ligne ajoutée à la fin de « openapi.yaml » depuis la prévisualisation")
   public void aLineAddedSinceThePreview() {
      String edited = CorrectedContracts.withBothDefects() + "# reviewed on main\n";
      sources.commit(LOCATION, edited, CorrectedContracts.outline(0, ADRESS, false));
      sources.revise(edited, CorrectedContracts.corrected() + "# reviewed on main\n");
   }

   @When("Inès ouvre la pull request de la correction de « {}»")
   public void inesOpensThePullRequestOf(String contract) {
      inesAsksForTheCorrectionOf(contract);
      inesOpensThePullRequestSheReviewed();
   }

   @When("Inès ouvre la pull request qu'elle a prévisualisée")
   public void inesOpensThePullRequestSheReviewed() {
      try {
         opened = openPullRequest.handle(
               new OpenContractCorrectionPullRequest(PAYMENTS_TEAM, previewed.contract(), previewed.digest(), INES));
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   @When("Karim de claims-team demande la correction de « {}»")
   public void karimAsksForTheCorrectionOf(String contract) {
      readBeforeKarim = sources.repositoriesRead();
      refusal = assertThrows(RuntimeException.class,
            () -> preview.handle(new PreviewContractCorrection(CLAIMS_TEAM, contract.strip(), KARIM)));
   }

   @Then("le constat « audit.references v1 » est corrigé en « #\\/components\\/schemas\\/Address » à la ligne 24")
   public void theReferenceIsCorrectedAtItsLine() {
      FindingCorrectionView correction = correctionOf("audit.references v1");
      assertEquals(List.of("corrected", ADDRESS, CorrectedContracts.REFERENCE_LINE),
            List.of(correction.outcome(), correction.correction(), correction.line()));
      assertEquals(
            List.of(List.of(new ReferenceReplacement(
                  new Reference(ADRESS, Location.of(POST_ORDERS, CorrectedContracts.REFERENCE_LINE)), ADDRESS))),
            sources.edits());
   }

   @Then("la prévisualisation ne modifie que la ligne 24 : 1 ligne retirée, 1 ligne ajoutée, les 76 autres identiques")
   public void thePreviewChangesLine24Only() {
      assertEquals(List.of(1, 1, 76), List.of(previewed.removedLines(), previewed.addedLines(), unchanged().size()));
      int removed = firstIndexOf(LineKind.REMOVED);
      assertEquals(CorrectedContracts.REFERENCE_LINE - 1, removed);
      assertEquals(
            List.of(new DiffLine(LineKind.REMOVED, original.lines().toList().get(removed)),
                  new DiffLine(LineKind.ADDED, original.lines().toList().get(removed).replace(ADRESS, ADDRESS))),
            previewed.diff().subList(removed, removed + 2));
      assertTrue(previewed.deliverable());
      assertTrue(previewed.branch().matches("foundry/openapi-[0-9a-f]{8}"), previewed.branch());
   }

   @Then("le constat « audit.error-responses v1 » est corrigé en « 400 » à l'opération « POST \\/orders »")
   public void theErrorResponseIsAdded() {
      FindingCorrectionView correction = correctionOf("audit.error-responses v1");
      assertEquals(List.of("corrected", "400", "POST /orders"),
            List.of(correction.outcome(), correction.correction(), correction.site()));
      assertEquals(List.of(List.of(
            new ResponseAddition(Location.of(POST_ORDERS, CorrectedContracts.POST_LINE), AddedResponse.BAD_REQUEST))),
            sources.edits());
   }

   @Then("la prévisualisation ajoute 2 lignes après la ligne 36 et n'en retire aucune")
   public void thePreviewAddsTwoLinesAfterLine36() {
      assertEquals(List.of(0, 2), List.of(previewed.removedLines(), previewed.addedLines()));
      assertEquals(CorrectedContracts.LAST_RESPONSE_LINE, firstIndexOf(LineKind.ADDED));
      assertEquals(original.lines().toList(), unchanged());
   }

   @Then("chaque commentaire du contrat d'origine est présent à l'identique dans le contrat corrigé")
   public void everyCommentIsKept() {
      List<String> comments = original.lines().filter(line -> line.contains("#") && !line.contains("$ref")).toList();
      assertEquals(6, comments.size());
      assertEquals(comments,
            unchanged().stream().filter(line -> line.contains("#") && !line.contains("$ref")).toList());
      assertTrue(previewed.revised().contains("$ref: '" + ADDRESS + "' # where the parcel goes"));
   }

   @Then("les {int} constats sont corrigés")
   public void theFindingsAreCorrected(int count) {
      assertEquals(count, previewed.corrected());
      assertEquals(count, previewed.corrections().size());
   }

   @Then("les lignes de l'extension x-microcks-operation et des quatre $ref vers common.yaml sont inchangées dans la prévisualisation")
   public void extensionsAndExternalReferencesAreUnchanged() {
      List<String> kept = original.lines()
            .filter(line -> line.contains("x-microcks") || line.contains("delay: 200") || line.contains("common.yaml#"))
            .toList();
      assertEquals(6, kept.size());
      assertEquals(kept, unchanged().stream().filter(kept::contains).toList());
      assertEquals(List.of(), previewed.diff().stream().filter(line -> line.kind() != LineKind.UNCHANGED)
            .map(DiffLine::text).filter(kept::contains).toList());
      assertEquals(CorrectedContracts.corrected(), previewed.revised());
   }

   @Then("chaque constat a cette issue :")
   public void eachFindingHasThisOutcome(DataTable table) {
      assertEquals(
            table.asMaps().stream().map(row -> List.of(row.get("règle"), row.get("raison")))
                  .collect(Collectors.toList()),
            previewed.corrections().stream().map(correction -> List.of(correction.citation(), correction.outcome()))
                  .toList());
      assertFalse(previewed.deliverable());
   }

   @Then("les constats « audit.references v1 » et « audit.error-responses v1 » ne sont pas corrigés : le contrat a changé depuis l'audit")
   public void theFindingsOfAChangedContractAreNotCorrected() {
      assertEquals(List.of("contract-changed", "contract-changed"),
            previewed.corrections().stream().map(FindingCorrectionView::outcome).toList());
      assertEquals(List.of(0, 0, false),
            List.of(previewed.addedLines(), previewed.removedLines(), previewed.deliverable()));
      assertEquals("", previewed.branch());
   }

   @Then("le journal de payments-team garde l'ouverture de la pull request {} par Inès pour « {}»")
   public void theJournalKeepsTheOpening(String address, String file) {
      List<ProposalItemDecided> kept = journal.decisions(PAYMENTS_TEAM);
      assertEquals(1, kept.size());
      ProposalItemDecided entry = kept.getFirst();
      assertEquals(List.of("PULL_REQUEST_OPENED", address, "ines", "contract correction", file.strip()),
            List.of(entry.ruling().verdict().decision().name(), entry.ruling().verdict().reason().text(),
                  entry.ruling().stamp().reviewer().name(), entry.item().key().operation().value(),
                  entry.item().key().itemName().value()));
   }

   @Then("le journal de payments-team ne garde aucune ouverture de pull request")
   public void theJournalKeepsNoOpening() {
      assertTrue(journal.decisions(PAYMENTS_TEAM).isEmpty());
   }

   @Then("la forge reçoit, sur la branche main de payments\\/order-api, le seul fichier « openapi.yaml » corrigé, sur la branche de la prévisualisation")
   public void theForgeReceivesTheCorrectedFile() {
      PullRequestDelivery delivery = sources.opened().getFirst();
      assertEquals(1, sources.opened().size());
      assertEquals(RepositoryBranch.of(Forge.GITHUB, ORDER_REPOSITORY.value(), "main"), delivery.base());
      assertEquals(List.of(new ProposedFile(FILE, CorrectedContracts.corrected())), delivery.files().stream().toList());
      inesAsksForTheCorrectionOf("git:" + FILE);
      assertEquals(previewed.branch(), delivery.branch().value());
      assertEquals(previewed.title(), delivery.description().title().value());
      assertEquals(List.of("https://github.com/payments/order-api/pull/1", delivery.branch().value()),
            List.of(opened.address().toString(), opened.branch().value()));
   }

   @Then("la forge n'écrit que si main contient encore « openapi.yaml » tel que Foundry l'a lu")
   public void theForgeExpectsTheContractAsRead() {
      assertEquals(List.of(new BaseFile(FILE, BlobId.of(original))), sources.opened().getFirst().expected());
   }

   @Then("la pull request est refusée : le contrat n'est pas dans le dépôt de l'équipe")
   public void thePullRequestIsRefusedOutsideTheRepository() {
      assertEquals("microcks:Order API-1.3.yaml", ((ContractNotInRepository) refusal).contract());
   }

   @Then("la prévisualisation de « microcks:Order API-1.3.yaml » ne peut pas être livrée")
   public void theMicrocksPreviewIsNotDeliverable() {
      inesAsksForTheCorrectionOf("microcks:Order API-1.3.yaml");
      assertEquals(List.of(2L, false, "microcks", ""), List.of(previewed.corrected(), previewed.deliverable(),
            previewed.source(), previewed.target().repository()));
      assertEquals(CorrectedContracts.corrected(), previewed.revised());
   }

   @Then("la prévisualisation de « git:openapi.yaml » corrige ses constats mais ne peut pas être livrée")
   public void theRepositoryPreviewIsNotDeliverable() {
      inesAsksForTheCorrectionOf("git:openapi.yaml");
      assertEquals(List.of(2L, false, "payments/order-api"),
            List.of(previewed.corrected(), previewed.deliverable(), previewed.target().repository()));
   }

   @Then("la pull request est refusée : la correction a changé depuis sa prévisualisation")
   public void thePullRequestOfAnOutdatedPreviewIsRefused() {
      assertEquals("git:openapi.yaml", ((ContractCorrectionOutdated) refusal).contract());
   }

   @Then("la forge n'a rien reçu")
   public void theForgeReceivedNothing() {
      assertEquals(List.of(), sources.opened());
   }

   @Then("la correction est refusée : aucun audit de « git:openapi.yaml » pour claims-team")
   public void theCorrectionOfAnotherTeamIsRefused() {
      assertEquals("git:" + FILE, ((ContractAuditNotFound) refusal).contract());
   }

   @Then("Karim n'a jamais lu le dépôt payments\\/order-api")
   public void karimNeverReadTheRepository() {
      assertEquals(readBeforeKarim, sources.repositoriesRead());
   }

   @Then("la pull request est refusée : Foundry n'atteint pas la branche main de payments\\/order-api")
   public void thePullRequestIsRefusedOnARepositoryNotAllowed() {
      assertEquals(RepositoryBranch.of(Forge.GITHUB, ORDER_REPOSITORY.value(), "main"),
            ((ForgeRepositoryNotFound) refusal).base());
   }

   @Then("la correction est refusée : « git:openapi.yaml » n'est plus dans sa source")
   public void theCorrectionOfADeletedContractIsRefused() {
      assertEquals("git:" + FILE, ((ContractNoLongerFound) refusal).contract());
   }

   private void inTheRepository(String content, ContractOutline outline) {
      original = content;
      sources.setUp(PAYMENTS_TEAM, new TeamSetup(new ContractSource(ORDER_REPOSITORY, new ContractFilePattern(FILE)),
            new DeliveryPlan(DeliveryChannel.named("zip"), Optional.empty())));
      sources.bind(PAYMENTS_TEAM, new RepositoryScope(Forge.GITHUB, "payments/*"));
      sources.allow(PAYMENTS_TEAM, ORDER_REPOSITORY);
      sources.commit(LOCATION, content, outline);
      sources.revise(content, CorrectedContracts.corrected());
   }

   private FindingCorrectionView correctionOf(String citation) {
      return previewed.corrections().stream().filter(correction -> correction.citation().equals(citation)).findFirst()
            .orElseThrow();
   }

   private List<String> unchanged() {
      return previewed.diff().stream().filter(line -> line.kind() == LineKind.UNCHANGED).map(DiffLine::text).toList();
   }

   private int firstIndexOf(LineKind kind) {
      return IntStream.range(0, previewed.diff().size()).filter(index -> previewed.diff().get(index).kind() == kind)
            .findFirst().orElse(-1);
   }

   /**
    * The words of the pull request, as the entry point's message files give them.
    */
   private static final class PlainWording implements ContractCorrectionWording {
      @Override
      public String title(Language language, String path) {
         return "foundry: correct " + path;
      }

      @Override
      public String body(Language language, String author, ContractCorrection correction,
            ContractCompatibility compatibility) {
         return correction.corrected() + " findings corrected for " + author;
      }
   }

   @Then("la prévisualisation montre les {int} contrôles de livraison passés, dans l'ordre du catalogue")
   public void theChecksPassed(int count) {
      assertEquals(List.of("openapi-valid", "api-examples-v1alpha1", "operation-keys", "arazzo-1.1", "no-secret",
            "ai-file-flagged"), previewed.checks().checks().stream().map(CheckVerdict::check).toList());
      assertEquals(List.of(count, 0),
            List.of(
                  (int) previewed.checks().checks().stream().filter(check -> check.outcome().equals("passed")).count(),
                  previewed.checks().checks().stream().mapToInt(check -> check.findings().size()).sum()));
      assertTrue(previewed.checks().deliverable());
   }

   @Then("les contrôles ont lu « openapi.yaml » corrigé comme contrat, aucun fichier d'exemples, et le titre et la description de la pull request")
   public void theChecksReadTheCorrectedContract() {
      assertEquals(List.of(), checkedCandidate.files().paths());
      assertEquals("openapi", checkedCandidate.proposed().subject().fileStem().value());
      assertEquals(List.of(FILE, previewed.revised()), checkedCandidate.contract()
            .map(contract -> List.of(contract.path().value(), contract.content().value())).orElseThrow());
      assertEquals(List.of(previewed.title(), previewed.body()),
            List.of(checkedCandidate.content().description().title().value(),
                  checkedCandidate.content().description().body().value()));
   }

   private CheckReport checked(DeliveryCandidate candidate) {
      checkedCandidate = candidate;
      return deliveryChecks.check(candidate);
   }

   @Given("un contrat corrigé que le contrôle « OpenAPI valide » refuse")
   public void aCorrectedContractTheOpenApiCheckRefuses() {
      deliveryChecks.finds(DeliveryCheck.OPENAPI_VALID,
            new CheckFinding(FindingReason.OPENAPI_INVALID, FILE, "paths./orders.post: responses missing"));
   }

   @Then("la prévisualisation montre le contrôle « {word} » en échec et ne peut pas être livrée")
   public void thePreviewShowsTheFailedCheck(String check) {
      assertEquals(List.of(check), previewed.checks().checks().stream()
            .filter(verdict -> verdict.outcome().equals("failed")).map(CheckVerdict::check).toList());
      assertFalse(previewed.checks().deliverable());
   }

   @Then("la pull request est refusée : le contrôle « {word} » est en échec")
   public void thePullRequestIsRefusedOnAFailedCheck(String check) {
      assertEquals(List.of(check),
            ((DeliveryBlocked) refusal).failed().stream().map(result -> result.check().code()).toList());
   }
}
