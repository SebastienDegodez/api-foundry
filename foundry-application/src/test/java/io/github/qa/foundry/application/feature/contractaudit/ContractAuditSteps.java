package io.github.qa.foundry.application.feature.contractaudit;

import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.application.contract.query.OwnedAudits;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;

import java.util.stream.IntStream;

import java.util.HashMap;

import io.github.qa.foundry.domain.contract.AuditRulesInvalid;

import io.github.qa.foundry.application.teamcontext.api.RetrieveAuditRuleChoicesHandler;

import io.github.qa.foundry.application.contract.query.AuditRuleList;

import io.github.qa.foundry.application.contract.query.ListAuditRules;

import io.github.qa.foundry.application.contract.query.ListAuditRulesHandler;

import io.github.qa.foundry.application.contract.query.TeamRulesets;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.contract.command.AuditContracts;
import io.github.qa.foundry.application.contract.command.AuditContractsHandler;
import io.github.qa.foundry.application.contract.query.AuditOverview;
import io.github.qa.foundry.application.contract.query.AuditOverview.AuditSummary;
import io.github.qa.foundry.application.contract.query.ContractAuditNotFound;
import io.github.qa.foundry.application.contract.query.ListContractAudits;
import io.github.qa.foundry.application.contract.query.ListContractAuditsHandler;
import io.github.qa.foundry.application.contract.query.RetrieveContractAudit;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.Finding;
import io.github.qa.foundry.domain.contract.Findings;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.RuleFamily;
import io.github.qa.foundry.domain.contract.RuleLevel;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

/**
 * Bindings of contract-audit.feature: the scenarios enter through the command
 * {@code AuditContracts} and the queries {@code ListContractAudits} and
 * {@code RetrieveContractAudit} of Contract governance, wired to Test design's
 * {@code ListTeamContracts} and Team context's published queries as the
 * composition root wires them; every gateway is the in-memory
 * {@link InMemorySources}. Scenario names start with their number (S1_, S2_) so
 * that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class ContractAuditSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS_TEAM = new TeamSpaceId("claims-team");
   private static final RepositoryName ORDER_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final String ORDER_FILE = "contracts/order-api.yaml";
   private static final Map<String, RuleFamily> FAMILIES = Map.of("validité", RuleFamily.VALIDITY, "réponses d'erreur",
         RuleFamily.ERROR_RESPONSES, "exemples", RuleFamily.EXAMPLES, "nommage", RuleFamily.NAMING);
   private static final Map<String, String> SETTINGS = Map.of("erreur", "error", "avertissement", "warning",
         "désactivée", "disabled");
   private static final Map<String, RuleLevel> LEVELS = Map.of("erreur", RuleLevel.ERROR, "avertissement",
         RuleLevel.WARNING);

   private final InMemorySources sources = new InMemorySources();
   private final TeamRulesets rulesets = new TeamRulesets(new RetrieveAuditRuleChoicesHandler(sources));
   private final AuditContractsHandler auditContracts = new AuditContractsHandler(
         new ListTeamContractsHandler(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), sources,
               new RetrieveDeclaredContractFilesHandler(sources), new RepositoryDeclaration(sources), sources, sources),
         sources, rulesets, sources, sources,
         new OwnedAudits(sources, new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
               new RetrieveDeclaredContractFilesHandler(sources),
               new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));
   private final ListContractAuditsHandler listContractAudits = new ListContractAuditsHandler(
         new OwnedAudits(sources, new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
               new RetrieveDeclaredContractFilesHandler(sources),
               new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));
   private final ListAuditRulesHandler listAuditRules = new ListAuditRulesHandler(rulesets);
   private final Map<TeamSpaceId, AuditOverview> runs = new HashMap<>();
   private RuntimeException refusal;
   private final RetrieveContractAuditHandler retrieveContractAudit = new RetrieveContractAuditHandler(
         new OwnedAudits(sources, new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
               new RetrieveDeclaredContractFilesHandler(sources),
               new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));

   private AuditOverview lastRun;
   private Findings firstFindings;
   private ContractAudited exported;
   private List<?> repositoriesReadBeforeClaims;

   @Given("Order API 1.3 importée dans Microcks, dont POST \\/orders référence « #\\/components\\/schemas\\/Adress », un schéma inexistant")
   public void orderApiWithAnUnresolvedReference() {
      importOrderApi();
   }

   @Given("Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent")
   public void orderApiWithOneDefectPerFamily() {
      importOrderApi();
   }

   @Given("Payment API 2.1, sans défaut, importée dans Microcks")
   public void paymentApiWithoutDefect() {
      sources.importApi(ApiIdentity.of("Payment API", "2.1"), "Payment API-2.1.yaml", AuditedContracts.PAYMENT_API,
            AuditedContracts.paymentApi());
   }

   @Given("Order API 1.3 dans le fichier « contracts\\/order-api.yaml » du dépôt payments\\/order-api de payments-team")
   public void orderApiInTheTeamRepository() {
      sources.setUp(PAYMENTS_TEAM, setupNaming(ORDER_REPOSITORY));
      sources.bind(PAYMENTS_TEAM, new RepositoryScope(Forge.GITHUB, "payments/*"));
      sources.commit(ContractLocation.of(Forge.GITHUB, ORDER_REPOSITORY.value(), "main", ORDER_FILE),
            AuditedContracts.ORDER_API, AuditedContracts.orderApi());
   }

   @Given("claims-team, dont la première configuration nomme aussi le dépôt payments\\/order-api, qui ne lui est pas lié")
   public void claimsTeamNamesARepositoryItIsNotBoundTo() {
      sources.setUp(CLAIMS_TEAM, setupNaming(ORDER_REPOSITORY));
      sources.bind(CLAIMS_TEAM, new RepositoryScope(Forge.GITHUB, "claims/*"));
   }

   @Given("un contrat importé dans Microcks dont la lecture échoue")
   public void aContractWhoseReadingFails() {
      sources.importBroken(ApiIdentity.of("Broken API", "1.0"), "Broken API-1.0.yaml");
   }

   @When("l'administrateur ne lie plus le dépôt payments\\/order-api à payments-team")
   public void theAdministratorUnbindsTheRepository() {
      sources.unbind(PAYMENTS_TEAM);
   }

   @Given("Microcks qui ne répond plus")
   public void microcksStopped() {
      sources.stopMicrocks();
   }

   @When("Inès lance l'audit des contrats de payments-team")
   public void inesAuditsHerTeamContracts() {
      lastRun = auditContracts.handle(new AuditContracts(PAYMENTS_TEAM));
      runs.put(PAYMENTS_TEAM, lastRun);
      firstFindings = orderApiInMicrocks().map(audited -> audited.audit().report().findings()).orElse(null);
   }

   @When("Inès relance l'audit des contrats de payments-team")
   public void inesAuditsAgain() {
      lastRun = auditContracts.handle(new AuditContracts(PAYMENTS_TEAM));
   }

   @When("Karim lance l'audit des contrats de claims-team")
   public void karimAuditsHisTeamContracts() {
      repositoriesReadBeforeClaims = sources.repositoriesRead();
      lastRun = auditContracts.handle(new AuditContracts(CLAIMS_TEAM));
      runs.put(CLAIMS_TEAM, lastRun);
   }

   @When("Inès exporte le rapport d'audit de « {}»")
   public void inesExportsTheReportOf(String contract) {
      exported = retrieveContractAudit.handle(new RetrieveContractAudit(PAYMENTS_TEAM, contract.strip()));
   }

   @Then("une erreur de la règle « audit.references v1 » de la famille validité nomme « #\\/components\\/schemas\\/Adress » à l'opération « POST \\/orders »")
   public void anErrorNamesTheReferenceAndTheOperation() {
      Finding finding = findingsOf("microcks:Order API-1.3.yaml").values().getFirst();
      assertEquals("audit.references v1", finding.citation().rule().identity().text());
      assertEquals(RuleFamily.VALIDITY, finding.citation().rule().family());
      assertEquals(RuleLevel.ERROR, finding.level());
      assertEquals(List.of("#/components/schemas/Adress"), finding.observation().arguments().values());
      assertEquals(List.of("POST /orders"), sites(finding));
   }

   @Then("l'audit d'Order API 1.3 donne ces constats, dans cet ordre :")
   public void theAuditGivesTheseFindings(DataTable table) {
      List<List<String>> expected = table.asMaps().stream()
            .map(row -> List.of(FAMILIES.get(row.get("famille")).name(), row.get("règle"),
                  LEVELS.get(row.get("niveau")).name(), Optional.ofNullable(row.get("nomme")).orElse(""),
                  row.get("où")))
            .toList();
      List<List<String>> actual = findingsOf("microcks:Order API-1.3.yaml").values().stream()
            .map(finding -> List.of(finding.citation().rule().family().name(),
                  finding.citation().rule().identity().text(), finding.level().name(),
                  String.join(", ", finding.observation().arguments().values()), String.join(", ", sites(finding))))
            .toList();
      assertEquals(expected, actual);
   }

   @Then("la liste des contrats audités montre {word} API {word} de {word} avec {int} erreur(s) et {int} avertissement(s)")
   public void theListShows(String api, String version, String source, int errors, int warnings) {
      AuditOverview listed = listContractAudits.handle(new ListContractAudits(PAYMENTS_TEAM));
      AuditSummary summary = listed
            .contracts().stream().filter(contract -> contract.apiName().equals(api + " API")
                  && contract.apiVersion().equals(version) && contract.source().equals(source.toLowerCase()))
            .findFirst().orElseThrow();
      assertEquals(List.of((long) errors, (long) warnings, InMemorySources.NOW),
            List.of(summary.errors(), summary.warnings(), summary.auditedAt()));
   }

   @Then("la liste des contrats audités donne à chaque source sa part :")
   public void eachSourcePlaysItsPart(DataTable table) {
      AuditOverview listed = listContractAudits.handle(new ListContractAudits(PAYMENTS_TEAM));
      Map<String, String> roles = listed.contracts().stream()
            .collect(Collectors.toMap(AuditSummary::key, AuditSummary::role));
      assertEquals(table.asMaps().stream().collect(Collectors.toMap(row -> row.get("contrat"), row -> row.get("part"))),
            roles);
   }

   @Then("le rapport contient {int} constats, chacun dans l'artefact « contracts\\/order-api.yaml » à ces lignes :")
   public void theReportKeepsEachLocation(int count, DataTable table) {
      Findings findings = exported.audit().report().findings();
      assertEquals(count, findings.values().size());
      assertEquals(ORDER_FILE, exported.audit().contract().origin().artifact());
      Map<String, String> expected = table.asMaps().stream()
            .collect(Collectors.toMap(row -> row.get("règle"), row -> row.get("lignes")));
      Map<String, String> actual = findings.values().stream()
            .collect(Collectors.toMap(finding -> finding.citation().rule().identity().text(),
                  finding -> finding.observation().locations().values().stream()
                        .map(location -> String.valueOf(location.line().number())).collect(Collectors.joining(", "))));
      assertEquals(expected, actual);
   }

   @Then("le rapport de Payment API 2.1 ne contient aucun constat")
   public void theReportOfACleanContractIsEmpty() {
      assertEquals(List.of(), findingsOf("microcks:Payment API-2.1.yaml").values());
   }

   @Then("claims-team n'a aucun contrat audité et son audit n'a jamais lu le dépôt payments\\/order-api")
   public void claimsTeamAuditedNothingAndNeverReadTheRepository() {
      assertEquals(List.of(), lastRun.contracts());
      assertEquals(repositoriesReadBeforeClaims, sources.repositoriesRead());
   }

   @Then("l'audit de « git:contracts\\/order-api.yaml » est introuvable pour claims-team")
   public void theAuditOfAnotherTeamIsNotFound() {
      ContractAuditNotFound refusal = assertThrows(ContractAuditNotFound.class,
            () -> retrieveContractAudit.handle(new RetrieveContractAudit(CLAIMS_TEAM, "git:" + ORDER_FILE)));
      assertEquals("git:" + ORDER_FILE, refusal.contract());
   }

   @Then("l'audit de « {}» est introuvable pour payments-team")
   public void theAuditIsNotFoundForPaymentsTeam(String contract) {
      assertThrows(ContractAuditNotFound.class,
            () -> retrieveContractAudit.handle(new RetrieveContractAudit(PAYMENTS_TEAM, contract.strip())));
   }

   @Then("la liste des contrats audités de payments-team compte {int} contrat(s)")
   public void theListCounts(int count) {
      assertEquals(count, listContractAudits.handle(new ListContractAudits(PAYMENTS_TEAM)).contracts().size());
   }

   @Then("l'audit signale Microcks injoignable")
   public void theAuditReportsMicrocksUnreached() {
      assertEquals(List.of("microcks"), lastRun.unreached());
   }

   @Then("l'audit d'Order API 1.3 donne les mêmes constats qu'au premier passage")
   public void theSameContractGivesTheSameFindings() {
      assertTrue(firstFindings.values().size() == 4);
      assertEquals(firstFindings, findingsOf("microcks:Order API-1.3.yaml"));
   }

   @Then("l'audit signale « {}» écarté de l'audit")
   public void theAuditListsTheContractLeftOut(String contract) {
      assertEquals(List.of(contract.strip()), lastRun.unreadable());
   }

   // Team rule levels (E1.18)
   @Given("le même contrat dans le fichier « contracts\\/order-api.yaml » du dépôt claims\\/order-api de claims-team")
   public void theSameContractInTheClaimsRepository() {
      RepositoryName claims = new RepositoryName(Forge.GITHUB, "claims/order-api");
      sources.setUp(CLAIMS_TEAM, setupNaming(claims));
      sources.bind(CLAIMS_TEAM, new RepositoryScope(Forge.GITHUB, "claims/*"));
      sources.commit(ContractLocation.of(Forge.GITHUB, claims.value(), "main", ORDER_FILE), AuditedContracts.ORDER_API,
            AuditedContracts.orderApi());
   }

   @Given("^([a-z-]+) règle « ([a-z.-]+) » en (erreur|avertissement|désactivée) dans .foundry/rules/audit.yaml, version (\\d+)$")
   public void theTeamSetsARule(String teamSpace, String rule, String level, int version) {
      sources.setRule(new TeamSpaceId(teamSpace), rule, SETTINGS.get(level), version);
   }

   @Given("^([a-z-]+) active le jeu « ([a-z]+) » dans .foundry/rules/audit.yaml, version (\\d+)$")
   public void theTeamEnablesASet(String teamSpace, String set, int version) {
      sources.enableSet(new TeamSpaceId(teamSpace), set, version);
   }

   @Given("Claims API 0.9 importée dans Microcks, dont l'opération GET \\/claims\\/\\{claimId} ne déclare aucun schéma de sécurité")
   public void claimsApiWithAnUnsecuredOperation() {
      sources.importApi(ApiIdentity.of("Claims API", "0.9"), "Claims API-0.9.yaml", AuditedContracts.CLAIMS_API,
            AuditedContracts.claimsApi());
   }

   @When("Inès tente l'audit des contrats de payments-team")
   public void inesTriesToAudit() {
      refusal = assertThrows(RuntimeException.class, () -> auditContracts.handle(new AuditContracts(PAYMENTS_TEAM)));
   }

   @Then("^([a-z-]+) voit la règle « ([a-z.-]+ v\\d+) » en (erreur|avertissement), avec le jeu de règles « ([a-z0-9 -]+) »$")
   public void theTeamSeesTheRuleAtItsLevel(String teamSpace, String rule, String level, String ruleset) {
      TeamSpaceId team = new TeamSpaceId(teamSpace);
      assertEquals(ruleset, runs.get(team).ruleset());
      List<String> levels = retrieveContractAudit.handle(new RetrieveContractAudit(team, "git:" + ORDER_FILE)).audit()
            .report().findings().values().stream()
            .filter(finding -> finding.citation().rule().identity().text().equals(rule))
            .map(finding -> finding.level().name()).distinct().toList();
      assertEquals(List.of(LEVELS.get(level).name()), levels);
   }

   @Then("une erreur de la règle « security.authentication v1 » cite « API2:2023 » à l'opération « GET \\/claims\\/\\{claimId} »")
   public void aSecurityFindingCitesItsCategory() {
      List<Finding> authentication = findingsOf("microcks:Claims API-0.9.yaml").values().stream()
            .filter(finding -> finding.citation().rule().identity().text().equals("security.authentication v1"))
            .toList();
      assertEquals(1, authentication.size());
      Finding finding = authentication.getFirst();
      assertEquals(RuleFamily.SECURITY, finding.citation().rule().family());
      assertEquals(RuleLevel.ERROR, finding.level());
      assertEquals("API2:2023", finding.observation().arguments().values().getFirst());
      assertEquals(List.of("GET /claims/{claimId}"), sites(finding));
   }

   @Then("le jeu de règles de payments-team couvre les 10 catégories de l'OWASP API Top 10, de API1:2023 à API10:2023")
   public void theSecuritySetCoversTheTenCategories() {
      List<String> security = listAuditRules.handle(new ListAuditRules(PAYMENTS_TEAM)).rules().stream()
            .filter(rule -> rule.family().equals("security")).map(AuditRuleList.AuditRuleRow::category).toList();
      assertEquals(IntStream.rangeClosed(1, 10).mapToObj(number -> "API" + number + ":2023").toList(), security);
   }

   @Then("l'audit d'Order API 1.3 ne donne aucun constat de la règle « {}»")
   public void noFindingOfTheDisabledRule(String rule) {
      assertEquals(List.of(), findingsOf("microcks:Order API-1.3.yaml").values().stream()
            .filter(finding -> finding.citation().rule().identity().id().equals(rule.strip())).toList());
   }

   @Then("l'audit indique {int} règle(s) désactivée(s)")
   public void theAuditCountsTheDisabledRules(int count) {
      assertEquals(count, lastRun.disabledRules().size());
      assertEquals(count, listContractAudits.handle(new ListContractAudits(PAYMENTS_TEAM)).disabledRules().size());
   }

   @Then("la liste des contrats audités de payments-team nomme le jeu de règles « {}» avec {int} règle(s) désactivée(s)")
   public void theListNamesTheRulesetOfItsAudits(String ruleset, int disabled) {
      AuditOverview listed = listContractAudits.handle(new ListContractAudits(PAYMENTS_TEAM));
      assertEquals(ruleset.strip(), listed.ruleset());
      assertEquals(disabled, listed.disabledRules().size());
      assertEquals(List.of(ruleset.strip()),
            listed.contracts().stream().map(AuditOverview.AuditSummary::ruleset).distinct().toList());
   }

   @Then("l'audit est refusé en nommant « {}»")
   public void theAuditIsRefusedNaming(String entry) {
      AuditRulesInvalid invalid = assertInstanceOf(AuditRulesInvalid.class, refusal);
      assertEquals(entry.strip(), invalid.entry());
   }

   private void importOrderApi() {
      sources.importApi(ApiIdentity.of("Order API", "1.3"), "Order API-1.3.yaml", AuditedContracts.ORDER_API,
            AuditedContracts.orderApi());
   }

   private Optional<ContractAudited> orderApiInMicrocks() {
      return listContractAudits.handle(new ListContractAudits(PAYMENTS_TEAM)).contracts().stream()
            .filter(contract -> contract.key().equals("microcks:Order API-1.3.yaml")).findFirst()
            .map(contract -> retrieveContractAudit
                  .handle(new RetrieveContractAudit(PAYMENTS_TEAM, "microcks:Order API-1.3.yaml")));
   }

   private Findings findingsOf(String contract) {
      return retrieveContractAudit.handle(new RetrieveContractAudit(PAYMENTS_TEAM, contract)).audit().report()
            .findings();
   }

   private static List<String> sites(Finding finding) {
      return finding.observation().locations().values().stream().map(Location::site).map(site -> site.name()).toList();
   }

   private static TeamSetup setupNaming(RepositoryName repository) {
      return new TeamSetup(new ContractSource(repository, new ContractFilePattern("contracts/*.yaml")),
            new DeliveryPlan(DeliveryChannel.named("zip"), Optional.empty()));
   }
}
