package io.github.qa.foundry.application.feature.contractaudit;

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
import io.github.qa.foundry.domain.contract.Ruleset;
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
   private static final Map<String, RuleLevel> LEVELS = Map.of("erreur", RuleLevel.ERROR, "avertissement",
         RuleLevel.WARNING);

   private final InMemorySources sources = new InMemorySources();
   private final Ruleset ruleset = Ruleset.foundry();
   private final AuditContractsHandler auditContracts = new AuditContractsHandler(new ListTeamContractsHandler(sources,
         new RetrieveDeclaredContractFilesHandler(sources), new RepositoryDeclaration(sources), sources, sources),
         sources, ruleset, sources, sources);
   private final ListContractAuditsHandler listContractAudits = new ListContractAuditsHandler(sources, ruleset);
   private final RetrieveContractAuditHandler retrieveContractAudit = new RetrieveContractAuditHandler(sources);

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
      assertEquals("foundry v1", listed.ruleset());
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

   @Then("l'audit de « git:contracts\\/order-api.yaml » est introuvable pour payments-team")
   public void theAuditOfAnUnboundRepositoryIsNotFound() {
      assertThrows(ContractAuditNotFound.class,
            () -> retrieveContractAudit.handle(new RetrieveContractAudit(PAYMENTS_TEAM, "git:" + ORDER_FILE)));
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
