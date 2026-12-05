package io.github.qa.foundry.application.feature.algorithmcatalogue;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.query.AlgorithmList;
import io.github.qa.foundry.application.design.query.AlgorithmList.AlgorithmRow;
import io.github.qa.foundry.application.design.query.AlgorithmList.AlgorithmState;
import io.github.qa.foundry.application.design.query.AlgorithmList.IgnoredReason;
import io.github.qa.foundry.application.design.query.ListAlgorithms;
import io.github.qa.foundry.application.design.query.ListAlgorithmsHandler;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.AlgorithmSource;
import io.github.qa.foundry.domain.design.BoundaryValuesV1;
import io.github.qa.foundry.domain.design.DeclaredAlgorithm;
import io.github.qa.foundry.domain.design.DesignAlgorithm;
import io.github.qa.foundry.domain.design.DesignedValue;
import io.github.qa.foundry.domain.design.EquivalencePartitionsV1;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;

/**
 * Bindings of algorithm-catalogue.feature: the catalogue the core declares, a
 * company algorithm, and the {@code config.yaml} of each team space (read by
 * the real adapter in foundry-infrastructure), entering through
 * {@code ListAlgorithms}. Scenario names start with their number (S1_…S5_) so
 * that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class AlgorithmCatalogueSteps {
   private static final Map<AlgorithmState, String> STATES = Map.of(AlgorithmState.ON, "activé", AlgorithmState.OFF,
         "désactivé", AlgorithmState.ALWAYS_ON, "toujours actif");
   private static final Map<IgnoredReason, String> REASONS = Map.of(IgnoredReason.UNKNOWN, "inconnu",
         IgnoredReason.ALWAYS_ON, "toujours actif");

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final List<DeclaredAlgorithm> declared = new ArrayList<>(
         List.of(new DeclaredAlgorithm(new BoundaryValuesV1(), new AlgorithmSource("core")),
               new DeclaredAlgorithm(new EquivalencePartitionsV1(), new AlgorithmSource("core"))));

   private AlgorithmList listed;

   @Given("l'espace « {}» sans algorithme désactivé")
   public void aTeamSpaceThatSwitchedNothingOff(String teamSpace) {
      teamFolder.switchOff(new TeamSpaceId(teamSpace.strip()));
   }

   @Given("^l'espace « ([^»]+) » dont .foundry/config.yaml désactive « ([^»]+) »$")
   public void aTeamSpaceThatSwitchedOff(String teamSpace, String algorithm) {
      teamFolder.switchOff(new TeamSpaceId(teamSpace), algorithm);
   }

   @Given("^l'espace « ([^»]+) » dont .foundry/config.yaml désactive « ([^»]+) » et « ([^»]+) »$")
   public void aTeamSpaceThatSwitchedTwoOff(String teamSpace, String first, String second) {
      teamFolder.switchOff(new TeamSpaceId(teamSpace), first, second);
   }

   @Given("^l'entreprise ajoute l'algorithme « ([^ ]+) v(\\d+) »$")
   public void aCompanyAddsAnAlgorithm(String id, int version) {
      declared.add(new DeclaredAlgorithm(new CompanyAlgorithm(new AlgorithmRef(id, version)),
            new AlgorithmSource("com.acme.Numbers")));
   }

   @When("Karim ouvre Contexte dans « {}»")
   public void karimOpensContext(String teamSpace) {
      listed = new ListAlgorithmsHandler(AlgorithmCatalog.of(declared),
            new RetrieveDisabledAlgorithmsHandler(teamFolder))
            .handle(new ListAlgorithms(new TeamSpaceId(teamSpace.strip())));
   }

   @Then("la zone des algorithmes liste :")
   public void theAlgorithmZoneLists(DataTable expected) {
      List<List<String>> rows = expected.asLists().stream().skip(1).map(row -> row.stream().map(String::strip).toList())
            .toList();
      assertEquals(rows, listed.algorithms().stream()
            .map(row -> List.of(row.algorithm(), String.valueOf(row.version()), STATES.get(row.state()))).toList());
   }

   @Then("^l'algorithme « ([^»]+) » est « ([^»]+) »$")
   public void anAlgorithmIs(String algorithm, String state) {
      assertEquals(state, listed.algorithms().stream().filter(row -> row.algorithm().equals(algorithm)).findFirst()
            .map(row -> STATES.get(row.state())).orElseThrow());
   }

   @Then("^le dernier algorithme listé est « ([^»]+) » en version (\\d+)$")
   public void theLastAlgorithm(String algorithm, int version) {
      AlgorithmRow last = listed.algorithms().getLast();
      assertEquals(List.of(algorithm, version), List.of(last.algorithm(), last.version()));
   }

   @Then("aucun nom de disabledAlgorithms n'est signalé")
   public void nothingIsReported() {
      assertTrue(listed.ignored().isEmpty());
   }

   @Then("les noms signalés sont :")
   public void theNamesReported(DataTable expected) {
      assertEquals(
            expected.asLists().stream().skip(1).map(row -> List.of(row.get(0).strip(), row.get(1).strip())).toList(),
            listed.ignored().stream().map(name -> List.of(name.name(), REASONS.get(name.reason()))).toList());
   }

   /** An algorithm a company declares: it designs no value. */
   private record CompanyAlgorithm(AlgorithmRef reference) implements DesignAlgorithm {
      @Override
      public List<DesignedValue> values(SchemaSpec field) {
         return List.of();
      }
   }
}
