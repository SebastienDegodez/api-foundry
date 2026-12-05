package io.github.qa.foundry.application.feature.apiownership;

import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.application.design.query.ScenarioLinks;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import io.github.qa.foundry.application.contract.query.ListContractAudits;
import io.github.qa.foundry.application.contract.query.ListContractAuditsHandler;
import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenarios;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenariosHandler;
import io.github.qa.foundry.application.design.command.ProposeContractExamplesHandler;
import io.github.qa.foundry.application.design.command.ProposeScenarioExamplesHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.contract.api.CorrectContract;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.contract.command.AuditContracts;
import io.github.qa.foundry.application.contract.command.AuditContractsHandler;
import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.application.contract.query.AuditOverview;
import io.github.qa.foundry.application.contract.query.AuditOverview.AuditSummary;
import io.github.qa.foundry.application.contract.query.OwnedAudits;
import io.github.qa.foundry.application.contract.query.ContractAuditNotFound;
import io.github.qa.foundry.application.contract.query.RetrieveContractAudit;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.contract.query.TeamRulesets;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.OwnedApi;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.command.ProposeImportedApiExamples;
import io.github.qa.foundry.application.design.command.ProposeImportedApiExamplesHandler;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.query.ListImportedApis;
import io.github.qa.foundry.application.design.query.ListImportedApisHandler;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAuditRuleChoicesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiOwnedByAnotherTeam;
import io.github.qa.foundry.domain.shared.ApiOwnerUnknown;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Bindings of api-ownership.feature: the API ownership rule at the use-case
 * level (§11 Isolation, E1.1, E1.5, E1.9). An API belongs to the team space an
 * administrator bound the repository of its Microcks importer to; every team
 * reads every API; only a team the owner admits changes it and sees its audit;
 * an API without an owner is common.
 */
public class ApiOwnershipSteps {
   private static final Pattern API = Pattern.compile("(.+) (\\S+)");
   private static final String COMMON = "commune";

   private final OwnershipSources sources = new OwnershipSources();
   private final ApiOwnership ownership = new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources));
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final Map<String, ApiIdentity> outlined = new HashMap<>();
   private final ListImportedApisHandler listImportedApis = new ListImportedApisHandler(ownership);
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, (api, examples) -> api.displayName(),
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource());
   private final ProposeImportedApiExamplesHandler proposeExamples = new ProposeImportedApiExamplesHandler(ownership,
         new RetrieveImportedContractHandler(sources), generateExamples);
   private final ApiChangeRights rights = new ApiChangeRights(ownership, contractReader);
   private final ProposeContractExamplesHandler proposeFileExamples = new ProposeContractExamplesHandler(rights,
         generateExamples);
   private final ProposeScenarioExamplesHandler proposeScenarioExamples = new ProposeScenarioExamplesHandler(rights,
         new GenerateExamplesFromScenariosHandler(new RetrieveGenerationSettingsHandler(teamFolder), contractReader,
               new ScenarioLinks(
                     new RetrieveGherkinMappingsHandler(teamSpace -> new GherkinMappings(List.of(), List.of())),
                     feature -> {
                        throw new AssertionError("no scenario of another team's API is read");
                     }),
               (api, examples) -> api.displayName(), new SubmitProposalHandler(proposals::save),
               new SeededDrawSource()));
   private final ListContractAuditsHandler listAudits = new ListContractAuditsHandler(
         new OwnedAudits(sources, ownership, new RetrieveDeclaredContractFilesHandler(sources),
               new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));
   private final AuditContractsHandler auditContracts = new AuditContractsHandler(
         new ListTeamContractsHandler(ownership, sources, new RetrieveDeclaredContractFilesHandler(sources),
               new RepositoryDeclaration(sources), sources, sources),
         content -> outline(outlined.get(content)),
         new TeamRulesets(new RetrieveAuditRuleChoicesHandler(teamSpace -> Optional.empty())),
         () -> java.time.Instant.parse("2026-12-03T10:00:00Z"), sources,
         new OwnedAudits(sources, ownership, new RetrieveDeclaredContractFilesHandler(sources),
               new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));
   private final RetrieveContractAuditHandler retrieveAudit = new RetrieveContractAuditHandler(
         new OwnedAudits(sources, new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
               new RetrieveDeclaredContractFilesHandler(sources),
               new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));
   private final CorrectContractHandler correctContract = new CorrectContractHandler(retrieveAudit,
         new RetrieveTeamContractHandler(ownership, sources, new RetrieveDeclaredContractFilesHandler(sources),
               new RepositoryDeclaration(sources), sources),
         content -> outline(outlined.get(content)), (content, edits) -> new EditedContract(content, List.of()));
   private final Map<TeamSpaceId, AuditOverview> audited = new HashMap<>();

   private List<OwnedApi> listed;
   private Runnable refused;

   @Given("l'administrateur lie les dépôts « payments\\/* » à payments-team et « shipping\\/* » à shipping-team")
   public void theAdministratorBindsTheRepositories() {
      bind("payments-team", "payments/*");
      bind("shipping-team", "shipping/*");
   }

   @Given("ces API importées dans Microcks :")
   public void theseApisImportedInMicrocks(DataTable apis) {
      apis.asMaps().forEach(row -> importApi(api(row.get("API")), row.get("dépôt de l'importeur"),
            Optional.ofNullable(row.get("labels")).map(List::of).orElse(List.of())));
   }

   @Given("l'administrateur lie aussi le dépôt « {word} » à {word}")
   public void theAdministratorAlsoBinds(String repository, String team) {
      bind(team, repository);
   }

   @Given("{word} {word} {word} importée dans Microcks depuis le dépôt « {word} »")
   public void anApiImportedFrom(String name, String apiName, String version, String repository) {
      importApi(ApiIdentity.of(name + " " + apiName, version), repository, List.of());
   }

   @Given("l'administrateur lie les dépôts Azure DevOps « {word} » à {word}")
   public void theAdministratorBindsAzureDevOpsRepositories(String repositories, String team) {
      sources.bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.AZURE_DEVOPS, repositories)));
   }

   @Given("{word} {word} {word} importée dans Microcks depuis le dépôt Azure DevOps « {word} »")
   public void anApiImportedFromAzureDevOps(String name, String apiName, String version, String repository) {
      importApi(ApiIdentity.of(name + " " + apiName, version),
            List.of(new RepositoryName(Forge.AZURE_DEVOPS, repository)), List.of());
   }

   @Given("un importeur de Microcks importe désormais Payment API 2.1 depuis le dépôt « {word} »")
   public void anImporterNowImportsPaymentApiFrom(String repository) {
      importApi(api("Payment API 2.1"), repository, List.of());
   }

   @When("{word} liste les API de Microcks")
   public void aTeamListsTheApis(String team) {
      listed = listImportedApis.handle(new ListImportedApis()).apis();
   }

   @Then("{word} voit ces API :")
   public void theTeamSeesTheseApis(String team, DataTable expected) {
      TeamSpaceId caller = new TeamSpaceId(team);
      assertEquals(expected.asMaps().stream()
            .map(row -> List.of(row.get("API"), row.get("propriétaire"), row.get("modifiable"),
                  Optional.ofNullable(row.get("labels")).orElse("")))
            .toList(),
            listed.stream().map(owned -> List.of(owned.api().displayName(), owner(owned),
                  owned.owner().admits(caller) ? "oui" : "non", String.join(",", owned.labels()))).toList());
   }

   @When("{word} génère les exemples de {word} {word} {word}")
   public void aTeamGeneratesTheExamples(String team, String name, String apiName, String version) {
      ApiIdentity api = ApiIdentity.of(name + " " + apiName, version);
      TeamSpaceId caller = new TeamSpaceId(team);
      refused = () -> proposeExamples
            .handle(new ProposeImportedApiExamples(team + "-" + api.name().value(), caller, api, List.of()));
      try {
         refused.run();
         refused = null;
      } catch (ApiOwnedByAnotherTeam | ApiOwnerUnknown refusal) {
         refused = () -> {
            throw refusal;
         };
      }
   }

   @Then("la génération est refusée : {word} {word} {word} appartient à {word}")
   public void theGenerationIsRefused(String name, String apiName, String version, String owner) {
      assertRefused(ApiIdentity.of(name + " " + apiName, version), owner);
   }

   @Then("{word} n'a aucune proposition")
   public void theTeamHasNoProposal(String team) {
      assertEquals(List.of(), proposals.allIn(new TeamSpaceId(team)));
   }

   @Then("payments-team et shipping-team ont chacune une proposition de Payment API 2.1")
   public void bothTeamsHaveAProposal() {
      assertEquals(List.of(api("Payment API 2.1"), api("Payment API 2.1")),
            List.of("payments-team", "shipping-team").stream()
                  .map(team -> new RetrieveProposalHandler(proposals)
                        .handle(new RetrieveProposal(new ProposalId(team + "-Payment API"), new TeamSpaceId(team)))
                        .subject().api())
                  .toList());
   }

   @Given("{word} a audité ses contrats")
   @When("{word} audite ses contrats")
   public void aTeamAuditsItsContracts(String team) {
      TeamSpaceId caller = new TeamSpaceId(team);
      audited.put(caller, auditContracts.handle(new AuditContracts(caller)));
   }

   @Then("l'audit de {word} liste {word} {word} {word}, et Payment API 2.1 marquée commune")
   public void theAuditListsTheTeamsApiAndTheCommonOne(String team, String name, String apiName, String version) {
      assertEquals(List.of(List.of(name + " " + apiName + " " + version, false), List.of("Payment API 2.1", true)),
            audited.get(new TeamSpaceId(team)).contracts().stream()
                  .map(summary -> List.<Object>of(summary.apiName() + " " + summary.apiVersion(), summary.common()))
                  .toList());
   }

   @Then("payments-team ne trouve pas l'audit de Shipping API 1.0")
   public void paymentsTeamDoesNotFindTheShippingAudit() {
      String shippingKey = audited.get(new TeamSpaceId("shipping-team")).contracts().stream()
            .filter(summary -> summary.apiName().equals("Shipping API")).map(AuditSummary::key).findFirst()
            .orElseThrow();
      assertThrows(ContractAuditNotFound.class,
            () -> retrieveAudit.handle(new RetrieveContractAudit(new TeamSpaceId("payments-team"), shippingKey)));
   }

   @When("payments-team demande la correction de Payment API 2.1")
   public void paymentsTeamAsksForTheCorrection() {
      TeamSpaceId caller = new TeamSpaceId("payments-team");
      String key = audited.get(caller).contracts().stream().filter(summary -> summary.apiName().equals("Payment API"))
            .map(AuditSummary::key).findFirst().orElseThrow();
      refused = () -> correctContract.handle(new CorrectContract(caller, key));
   }

   @Then("l'audit de payments-team ne liste plus Payment API 2.1")
   public void theAuditNoLongerListsPaymentApi() {
      assertEquals(List.of("Order API"), listAudits.handle(new ListContractAudits(new TeamSpaceId("payments-team")))
            .contracts().stream().map(AuditSummary::apiName).toList());
   }

   @Then("la correction est refusée comme celle d'un audit absent")
   public void theCorrectionIsRefusedAsAnAbsentAudit() {
      assertThrows(ContractAuditNotFound.class, refused::run);
   }

   @When("{word} envoie le contrat d'Order API 1.3 en fichier")
   public void aTeamSendsTheOrderContractAsAFile(String team) {
      attempt(() -> proposeFileExamples.handle(
            new GenerateExamples(team + "-file", new TeamSpaceId(team), contract(api("Order API 1.3")), List.of())));
   }

   @When("{word} envoie le contrat d'Order API 1.3 avec ses scénarios Gherkin")
   public void aTeamSendsTheOrderContractWithItsScenarios(String team) {
      attempt(() -> proposeScenarioExamples.handle(new GenerateExamplesFromScenarios(team + "-scenarios",
            new TeamSpaceId(team), contract(api("Order API 1.3")), List.of())));
   }

   @When("{word} envoie le contrat de Claims API 0.9 en fichier")
   public void aTeamSendsAContractMicrocksDoesNotHold(String team) {
      ApiIdentity claims = api("Claims API 0.9");
      contractReader.prepare(OwnershipSources.artifact(claims),
            ContractMother.restContract(claims.displayName(), List.of(new OperationKey("GET /claims"))));
      teamFolder.configure(new TeamSpaceId(team), "4211");
      attempt(() -> proposeFileExamples
            .handle(new GenerateExamples(team + "-file", new TeamSpaceId(team), contract(claims), List.of())));
   }

   @Then("{word} a une proposition de Claims API 0.9")
   public void theTeamHasAProposalOfClaims(String team) {
      assertEquals(api("Claims API 0.9"), new RetrieveProposalHandler(proposals)
            .handle(new RetrieveProposal(new ProposalId(team + "-file"), new TeamSpaceId(team))).subject().api());
   }

   @Given("un second importeur actif de Microcks importe aussi Order API 1.3 depuis le dépôt « {word} »")
   public void aSecondImporterAlsoImportsOrderApi(String repository) {
      ApiIdentity order = api("Order API 1.3");
      ImportedApi first = sources.importedApis().stream().filter(imported -> imported.api().equals(order)).findFirst()
            .orElseThrow();
      sources.importApi(new ImportedApi(order,
            java.util.stream.Stream
                  .concat(first.repositories().stream(), OwnershipSources.repository(repository).stream()).toList(),
            first.labels()));
   }

   @Given("{word} {word} {word} importée dans Microcks par l'importeur du dépôt « {word} », dont le dernier import a échoué")
   public void anApiOfAnUnlinkedImporter(String name, String apiName, String version, String repository) {
      ApiIdentity api = ApiIdentity.of(name + " " + apiName, version);
      importApi(api, List.of(), List.of());
      sources.importApi(
            new ImportedApi(api, List.of(), List.of(), OwnershipSources.repository(repository).stream().toList()));
   }

   @Given("{word} {word} {word} importée dans Microcks par l'importeur du dépôt « {word} », dont le dernier import a échoué, et nommée par l'importeur arrêté du dépôt « {word} »")
   public void anApiOfAFailedImporterAndAStoppedOne(String name, String apiName, String version, String failed,
         String stopped) {
      ApiIdentity api = ApiIdentity.of(name + " " + apiName, version);
      importApi(api, List.of(), List.of());
      sources.importApi(new ImportedApi(api, List.of(), List.of(),
            java.util.stream.Stream
                  .concat(OwnershipSources.repository(failed).stream(), OwnershipSources.repository(stopped).stream())
                  .toList()));
   }

   @Given("l'importeur du dépôt « {word} », qui peut importer Order API 1.3, a échoué son dernier import")
   public void anotherImporterOfOrderApiFailed(String repository) {
      ImportedApi order = sources.importedApis().stream()
            .filter(imported -> imported.api().equals(api("Order API 1.3"))).findFirst().orElseThrow();
      sources.importApi(new ImportedApi(order.api(), order.repositories(), order.labels(),
            OwnershipSources.repository(repository).stream().toList()));
   }

   @Then("{word} voit ces propriétaires :")
   public void theTeamSeesTheseOwners(String team, DataTable expected) {
      TeamSpaceId caller = new TeamSpaceId(team);
      assertEquals(
            expected.asMaps().stream()
                  .map(row -> List.of(row.get("API"), row.get("propriétaire"), row.get("modifiable"))).toList(),
            listed.stream().map(owned -> List.of(owned.api().displayName(), ownerOrUnknown(owned),
                  owned.owner().admits(caller) ? "oui" : "non")).toList());
   }

   @When("{word} envoie en fichier le contrat de {word} {word} {word}")
   public void aTeamSendsAContractAsAFile(String team, String name, String apiName, String version) {
      ApiIdentity api = ApiIdentity.of(name + " " + apiName, version);
      refused = () -> proposeFileExamples
            .handle(new GenerateExamples(team + "-file", new TeamSpaceId(team), contract(api), List.of()));
   }

   @Then("la modification est refusée : le propriétaire de {word} {word} {word} est inconnu")
   public void theChangeIsRefusedForAnUnknownOwner(String name, String apiName, String version) {
      ApiOwnerUnknown refusal = assertThrows(ApiOwnerUnknown.class, refused::run);
      assertEquals(ApiIdentity.of(name + " " + apiName, version), refusal.api());
   }

   @Then("{word} lit le contrat de {word} {word} {word}")
   public void theTeamReadsTheContract(String team, String name, String apiName, String version) {
      ApiIdentity api = ApiIdentity.of(name + " " + apiName, version);
      assertEquals(OwnershipSources.content(api),
            new RetrieveImportedContractHandler(sources).handle(new RetrieveImportedContract(api)).content());
   }

   private static String ownerOrUnknown(OwnedApi owned) {
      if (owned.owner().isUnknown()) {
         return "inconnu";
      }
      return owner(owned);
   }

   private void attempt(Runnable change) {
      refused = change;
      try {
         change.run();
         refused = null;
      } catch (ApiOwnedByAnotherTeam refusal) {
         refused = () -> {
            throw refusal;
         };
      }
   }

   private static ContractDocument contract(ApiIdentity api) {
      return new ContractDocument(OwnershipSources.artifact(api), OwnershipSources.content(api));
   }

   private void assertRefused(ApiIdentity api, String owner) {
      ApiOwnedByAnotherTeam refusal = assertThrows(ApiOwnedByAnotherTeam.class, refused::run);
      assertEquals(List.of(api, List.of(new TeamSpaceId(owner))), List.of(refusal.api(), refusal.owner().teams()));
   }

   private void bind(String team, String repository) {
      sources.bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GITHUB, repository)));
   }

   private void importApi(ApiIdentity api, String repository, List<String> labels) {
      importApi(api, OwnershipSources.repository(repository).stream().toList(), labels);
   }

   private void importApi(ApiIdentity api, List<RepositoryName> repositories, List<String> labels) {
      sources.importApi(new ImportedApi(api, repositories, labels));
      outlined.put(OwnershipSources.content(api), api);
      contractReader.prepare(OwnershipSources.artifact(api),
            ContractMother.restContract(api.displayName(), List.of(new OperationKey("GET /items"))));
      Set.of("payments-team", "shipping-team").forEach(team -> teamFolder.configure(new TeamSpaceId(team), "4211"));
   }

   private static String owner(OwnedApi owned) {
      return owned.owner().isCommon()
            ? COMMON
            : String.join(",", owned.owner().teams().stream().map(TeamSpaceId::value).toList());
   }

   private static ApiIdentity api(String displayed) {
      Matcher matcher = API.matcher(displayed);
      matcher.matches();
      return ApiIdentity.of(matcher.group(1), matcher.group(2));
   }

   private static ContractOutline outline(ApiIdentity api) {
      return new ContractOutline(api, new OutlineBody(new OperationOutlines(List.of()),
            new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of()))));
   }
}
