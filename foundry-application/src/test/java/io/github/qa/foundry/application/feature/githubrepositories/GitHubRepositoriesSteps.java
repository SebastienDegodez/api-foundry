package io.github.qa.foundry.application.feature.githubrepositories;

import io.github.qa.foundry.application.teamcontext.AdminBindings;
import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.command.ProposeContractExamplesHandler;
import io.github.qa.foundry.application.design.command.ProposeRepositoryContractExamples;
import io.github.qa.foundry.application.design.command.ProposeRepositoryContractExamplesHandler;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.shared.RepositoryOwnedByAnotherTeam;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import java.util.ArrayList;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertNull;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContract;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContractHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescription;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.command.OpenPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.design.port.RepositoryContractNotFound;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import java.util.HashMap;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * Bindings of github-repositories.feature: the scenarios enter through the use
 * cases of Test design ({@code RetrieveRepositoryContract},
 * {@code InspectContract}, {@code GenerateExamples}) and of Proposal and
 * decision ({@code OpenPullRequest}), with an in-memory repository, an
 * in-memory delivery port and the scripted double of the gateway
 * DeliveryChecks. Scenario names start with their number (S1_, S2_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class GitHubRepositoriesSteps {
   private static final ApiIdentity ORDER_API = ApiIdentity.of("Order API", "1.3");
   private static final List<OperationKey> ORDER_OPERATIONS = List.of(new OperationKey("POST /orders"),
         new OperationKey("GET /orders"), new OperationKey("GET /orders/{id}"), new OperationKey("PUT /orders/{id}"),
         new OperationKey("DELETE /orders/{id}"), new OperationKey("POST /orders/{id}/cancel"));
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ProposalId PROPOSAL = new ProposalId("7f3a9c2e-41d0-4b8e-9c3a-0e5f1a2b3c4d");
   private static final String EXAMPLES_FILE = "examples/order-api-1.3.examples.yaml";
   private static final SubmittedFile ORDER_CONTRACT = new SubmittedFile("openapi.yaml",
         "openapi: 3.0.3\ninfo:\n  title: Order API\n  version: \"1.3\"\npaths: {}\n");
   private static final Map<String, DeliveryCheck> CHECKS = Map.of("APIExamples valides contre v1alpha1",
         DeliveryCheck.API_EXAMPLES_VALID);
   private static final ReviewItemDraft NOMINAL = new ReviewItemDraft(new OperationKey("GET /orders"), "nominal",
         "nominal");

   private final InMemoryRepositoryContracts repositories = new InMemoryRepositoryContracts();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryPullRequestForge forge = new InMemoryPullRequestForge();
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
   private final SubmitProposalHandler submitProposal = new SubmitProposalHandler(proposals::save);
   private final DeliveryGate gate = DeliveryGates.gate(DeliveryGates.KEEP_FILES, checks);
   private final Map<TeamSpaceId, AllowedRepositories> allowed = new HashMap<>(
         Map.of(PAYMENTS, new AllowedRepositories(List.of(new RepositoryName(Forge.GITHUB, "payments/order-api")))));
   private final RepositoryAccess access = AdminBindings
         .declaredAndBound(teamSpace -> allowed.getOrDefault(teamSpace, AllowedRepositories.none()));
   private final RetrieveRepositoryContractHandler retrieveRepositoryContract = new RetrieveRepositoryContractHandler(
         repositories, access);
   private final InspectContractHandler inspectContract = new InspectContractHandler(contractReader);
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, (api, examples) -> api.displayName(),
         submitProposal, AlgorithmCatalog.of(List.of()), new SeededDrawSource());
   private final AcceptItemHandler acceptItem = new AcceptItemHandler(proposals, proposals::save,
         new InMemoryDecisionJournal(), new FixedDecisionClock());
   private final EditPullRequestDescriptionHandler editDescription = new EditPullRequestDescriptionHandler(proposals,
         proposals::save);
   private final List<TeamBinding> bindings = new ArrayList<>();
   private final IdentifyRepositoryOwnerHandler owners = new IdentifyRepositoryOwnerHandler(
         () -> new RepositoryOwners(bindings));
   private final OpenPullRequestHandler openPullRequest = new OpenPullRequestHandler(proposals, proposals::save, gate,
         forge, access, owners);
   private final ProposeRepositoryContractExamplesHandler proposeRepositoryExamples = new ProposeRepositoryContractExamplesHandler(
         owners, retrieveRepositoryContract,
         new ProposeContractExamplesHandler(new ApiChangeRights(new ApiOwnership(new MicrocksContracts() {
            @Override
            public List<ImportedApi> importedApis() {
               throw new MicrocksUnavailable();
            }

            @Override
            public Optional<ContractDocument> contractOf(ApiIdentity api) {
               throw new MicrocksUnavailable();
            }
         }, owners), contractReader), generateExamples));

   private ContractDocument read;
   private ContractOverview overview;
   private OpenedPullRequest opened;
   private RuntimeException refusal;

   /**
    * Karim's team space has its seed, so that a generation can run; the seed
    * decides no outcome of these scenarios.
    */
   public GitHubRepositoriesSteps() {
      teamFolder.configure(PAYMENTS, "4211");
   }

   // S1_Karim déclare le contrat openapi.yaml de payments/order-api comme source
   // et Foundry affiche ses opérations
   @Given("^le contrat OpenAPI « ([^»]+) » d'Order API 1.3 avec (\\d+) opérations sur la branche « ([^»]+) » du dépôt GitHub « ([^»]+) »$")
   public void aContractOnABranch(String path, int count, String branch, String repository) {
      ContractDocument contract = new ContractDocument(path, "contrat Order API 1.3 de " + repository);
      repositories.put(ContractLocation.of(Forge.GITHUB, repository, branch, path), contract);
      contractReader.prepare(path, ContractMother.restContract(ORDER_API.displayName(), ORDER_OPERATIONS));
      assertEquals(count, ORDER_OPERATIONS.size());
   }

   @When("^Karim déclare le fichier « ([^»]+) » de la branche « ([^»]+) » du dépôt « ([^»]+) » comme source$")
   public void karimDeclaresTheFile(String path, String branch, String repository) {
      read = retrieveRepositoryContract.handle(
            new RetrieveRepositoryContract(PAYMENTS, ContractLocation.of(Forge.GITHUB, repository, branch, path)));
      overview = inspectContract.handle(new InspectContract(read));
   }

   // S5_Claire, d'une autre équipe, ne lit pas le contrat du dépôt de l'équipe de
   // Karim
   @When("^Claire, de l'équipe « ([^»]+) », déclare le fichier « ([^»]+) » de la branche « ([^»]+) » du dépôt « ([^»]+) » comme source$")
   public void anotherTeamDeclaresTheFile(String team, String path, String branch, String repository) {
      try {
         read = retrieveRepositoryContract.handle(new RetrieveRepositoryContract(new TeamSpaceId(team),
               ContractLocation.of(Forge.GITHUB, repository, branch, path)));
      } catch (RepositoryContractNotFound notFound) {
         refusal = notFound;
      }
   }

   @Then("^le contrat n'est pas trouvé, comme un fichier absent$")
   public void theContractIsNotFound() {
      assertInstanceOf(RepositoryContractNotFound.class, refusal);
      assertNull(read, "aucun contrat n'est lu");
   }

   @Then("^le dépôt n'est pas lu$")
   public void theRepositoryIsNotRead() {
      assertEquals(0, repositories.reads(), "le dépôt n'est pas lu");
   }

   // S6_Karim n'ouvre pas de PR dans un dépôt que son équipe n'a pas autorisé
   @Then("^le dépôt n'est pas atteint, comme un dépôt où la GitHub App n'est pas installée$")
   public void theRepositoryIsNotReached() {
      assertInstanceOf(ForgeRepositoryNotFound.class, refusal);
   }

   @Then("^la proposition n'est pas validée$")
   public void theProposalIsNotApproved() {
      assertEquals(false,
            new RetrieveProposalHandler(proposals).handle(new RetrieveProposal(PROPOSAL, PAYMENTS)).approved());
   }

   @Then("^Foundry affiche les (\\d+) opérations d'Order API 1.3 lues dans le dépôt$")
   public void foundryShowsTheOperations(int count) {
      assertNotNull(overview, "le contrat lu est inspecté");
      assertEquals("Order API", overview.apiName());
      assertEquals("1.3", overview.apiVersion());
      assertEquals(count, overview.operations().size());
      assertEquals(ORDER_OPERATIONS, overview.operations());
   }

   @Then("la génération part du contrat lu dans le dépôt")
   public void theGenerationStartsFromTheContractRead() {
      generateExamples.handle(new GenerateExamples(PROPOSAL.value(), PAYMENTS, read));
      ProposalReview review = new RetrieveProposalHandler(proposals).handle(new RetrieveProposal(PROPOSAL, PAYMENTS));
      assertEquals(ORDER_API, review.subject().api());
      assertEquals(ORDER_OPERATIONS, review.items().stream().map(item -> item.key().operation()).distinct().toList());
   }

   // S2_Karim ouvre la PR d'une proposition relue et une branche dédiée la porte
   // avec le titre et la description relus
   @Given("^une proposition relue d'« Order API 1.3 » dont les contrôles sont au vert$")
   public void aReviewedProposalWithGreenChecks() {
      submitAndReview("apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n");
   }

   @Given("^la description de PR relue « ([^»]+) » avec le texte « ([^»]+) »$")
   public void theReviewedDescription(String title, String body) {
      editDescription.handle(new EditPullRequestDescription(PROPOSAL, PAYMENTS, title, body));
   }

   @When("^Karim (?:ouvre|tente d'ouvrir) la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")
   public void karimOpensThePullRequest(String base, String repository) {
      try {
         opened = openPullRequest.handle(new OpenPullRequest(PROPOSAL, PAYMENTS,
               RepositoryBranch.of(Forge.GITHUB, repository, base), new Reviewer("Karim")));
      } catch (DeliveryBlocked | ForgePermissionMissing | ForgeRepositoryNotFound
            | RepositoryOwnedByAnotherTeam refused) {
         refusal = refused;
      }
   }

   @Then("^la branche « ([^»]+) », propre à la proposition, est créée depuis « ([^»]+) » avec le fichier « ([^»]+) »$")
   public void theBranchIsCreated(String branch, String base, String file) {
      assertNotNull(opened, "la PR est ouverte");
      assertEquals(new BranchName(branch), opened.branch());
      PullRequestDelivery delivery = onlyDelivery();
      assertEquals(new BranchName(branch), delivery.branch());
      assertEquals(new BranchName(base), delivery.base().branch());
      assertEquals(List.of(file), delivery.files().stream().map(ProposedFile::path).toList());
   }

   @Then("^la PR « ([^»]+) » est ouverte avec la description « ([^»]+) »$")
   public void thePullRequestCarriesTheReviewedText(String title, String body) {
      PullRequestDelivery delivery = onlyDelivery();
      assertEquals(title, delivery.description().title().value());
      assertEquals(body, delivery.description().body().value());
   }

   // S3_Karim ne peut pas ouvrir la PR quand le fichier APIExamples est invalide
   @Given("^une proposition relue d'« Order API 1.3 » dont le fichier APIExamples « ([^»]+) » contient la propriété inconnue « ([^»]+) » à sa racine$")
   public void aReviewedProposalWithAnUnknownProperty(String path, String property) {
      checks.finds(DeliveryCheck.API_EXAMPLES_VALID, new CheckFinding(FindingReason.UNKNOWN_PROPERTY, path, property));
      submitAndReview(property + ": relu par Karim\nkind: APIExamples\n");
   }

   @Then("la PR n'est pas ouverte")
   public void thePullRequestIsNotOpened() {
      assertNull(opened, "aucune PR n'est ouverte");
      assertEquals(List.of(), forge.opened(), "rien n'est envoyé au dépôt");
   }

   @Then("^le contrôle en échec « ([^»]+) » est nommé avec sa cause « ([^»]+) »$")
   public void theFailedCheckIsNamed(String check, String cause) {
      DeliveryBlocked blocked = assertInstanceOf(DeliveryBlocked.class, refusal, "un contrôle bloque la PR");
      assertEquals(List.of(CHECKS.get(check)), blocked.failed().stream().map(result -> result.check()).toList());
      assertEquals(List.of(cause), blocked.failed().get(0).findings().stream().map(CheckFinding::detail).toList());
   }

   // S4_Karim apprend que la GitHub App n'a pas le droit d'écrire sur le dépôt
   @Given("^une GitHub App sans la permission « ([^»]+) » sur le dépôt « ([^»]+) »$")
   public void aGitHubAppWithoutPermission(String permission, String repository) {
      assertEquals("contents:write", permission);
      forge.withoutContentsWrite();
   }

   @Then("^l'erreur nomme la permission manquante « ([^»]+) »$")
   public void theErrorNamesTheMissingPermission(String permission) {
      ForgePermissionMissing missing = assertInstanceOf(ForgePermissionMissing.class, refusal,
            "la PR est refusée faute de permission");
      assertEquals(permission, missing.permission());
   }

   // S7, S8, S9: the administrator's binding decides who changes a repository
   // (API ownership rule)
   @Given("^l'administrateur lie le dépôt « ([^»]+) » à « ([^»]+) »$")
   public void theAdministratorBinds(String repository, String team) {
      bindings.add(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GITHUB, repository)));
   }

   @When("^Karim propose les exemples du fichier « ([^»]+) » de la branche « ([^»]+) » du dépôt « ([^»]+) »$")
   public void karimProposesTheExamplesOfTheRepositoryContract(String path, String branch, String repository) {
      try {
         proposeRepositoryExamples.handle(new ProposeRepositoryContractExamples(PROPOSAL.value(), PAYMENTS,
               ContractLocation.of(Forge.GITHUB, repository, branch, path), List.of()));
      } catch (RepositoryOwnedByAnotherTeam refused) {
         refusal = refused;
      }
   }

   @Then("^la demande est refusée : le dépôt « ([^»]+) » appartient à « ([^»]+) »$")
   public void theRequestIsRefused(String repository, String team) {
      RepositoryOwnedByAnotherTeam refused = assertInstanceOf(RepositoryOwnedByAnotherTeam.class, refusal);
      assertEquals(List.of(new RepositoryName(Forge.GITHUB, repository), List.of(new TeamSpaceId(team))),
            List.of(refused.repository(), refused.owner().teams()));
   }

   @Then("^aucune proposition n'est créée pour Karim$")
   public void karimHasNoProposal() {
      assertEquals(List.of(), proposals.allIn(PAYMENTS));
   }

   @Then("^Karim a une proposition d'Order API 1.3$")
   public void karimHasAProposal() {
      assertEquals(ORDER_API,
            new RetrieveProposalHandler(proposals).handle(new RetrieveProposal(PROPOSAL, PAYMENTS)).subject().api());
   }

   @Then("aucune branche n'est créée")
   public void noBranchIsCreated() {
      assertNull(opened, "aucune PR n'est ouverte");
      assertEquals(List.of(), forge.opened(), "aucune branche n'est créée");
   }

   private void submitAndReview(String examples) {
      submitProposal.handle(new SubmitProposal(PROPOSAL.value(), PAYMENTS, "Order API", "1.3", "order-api-1.3",
            List.of(new SubmittedFile(EXAMPLES_FILE, examples)), List.of(NOMINAL), List.of(), List.of(), List.of(),
            Optional.of(ORDER_CONTRACT)));
      acceptItem.handle(new AcceptItem(PROPOSAL, PAYMENTS,
            new ReviewItemKey(NOMINAL.operation(), new ItemName(NOMINAL.itemName())), new Reviewer("Karim")));
   }

   private PullRequestDelivery onlyDelivery() {
      List<PullRequestDelivery> deliveries = forge.opened();
      assertEquals(1, deliveries.size(), "une seule PR est ouverte");
      return deliveries.get(0);
   }
}
