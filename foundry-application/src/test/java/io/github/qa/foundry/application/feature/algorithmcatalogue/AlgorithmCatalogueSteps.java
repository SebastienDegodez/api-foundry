package io.github.qa.foundry.application.feature.algorithmcatalogue;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.query.AlgorithmList;
import io.github.qa.foundry.application.design.query.ListAlgorithms;
import io.github.qa.foundry.application.design.query.ListAlgorithmsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.AlgorithmSource;
import io.github.qa.foundry.domain.design.BoundaryValuesV1;
import io.github.qa.foundry.domain.design.DeclaredAlgorithm;
import io.github.qa.foundry.domain.design.EquivalencePartitionsV1;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Bindings of algorithm-catalogue.feature: the catalogue the core declares and
 * the {@code config.yaml} of each team space, entering through
 * {@code ListAlgorithms}. Scenario names start with their number (S1_…S4_) so
 * that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class AlgorithmCatalogueSteps {
   private final ConfigurationTexts configurations = new ConfigurationTexts();

   private AlgorithmCatalog catalog;
   private AlgorithmList listed;

   @Given("le catalogue des algorithmes « boundary.values v1 » et « equivalence.partitions v1 »")
   public void theCatalogueOfTheCore() {
      catalog = AlgorithmCatalog.of(List.of(new DeclaredAlgorithm(new BoundaryValuesV1(), new AlgorithmSource("core")),
            new DeclaredAlgorithm(new EquivalencePartitionsV1(), new AlgorithmSource("core"))));
   }

   @Given("l'espace « {}» sans algorithme désactivé")
   public void aTeamSpaceThatSwitchedNothingOff(String teamSpace) {
      configurations.write(new TeamSpaceId(teamSpace.strip()), "seed: 4211\n");
   }

   @Given("l'espace « {}» dont .foundry\\/config.yaml désactive « {}»")
   public void aTeamSpaceThatSwitchedOff(String teamSpace, String algorithm) {
      configurations.write(new TeamSpaceId(teamSpace.strip()),
            "seed: 4211\ndisabledAlgorithms: [" + algorithm.strip() + "]\n");
   }

   @Given("l'espace « {}» dont .foundry\\/config.yaml n'est pas un texte UTF-8")
   public void aTeamSpaceWhoseConfigurationIsNotText(String teamSpace) {
      configurations.makeUnreadable(new TeamSpaceId(teamSpace.strip()));
   }

   @When("Karim ouvre Contexte dans « {}»")
   public void karimOpensContext(String teamSpace) {
      listed = new ListAlgorithmsHandler(catalog, new RetrieveDisabledAlgorithmsHandler(configurations))
            .handle(new ListAlgorithms(new TeamSpaceId(teamSpace.strip())));
   }

   @Then("la zone des algorithmes liste :")
   public void theAlgorithmZoneLists(DataTable expected) {
      List<List<String>> rows = expected.asLists().stream().skip(1).toList();
      assertEquals(rows, listed.algorithms().stream()
            .map(row -> List.of(row.algorithm(), String.valueOf(row.version()), row.enabled() ? "activé" : "désactivé"))
            .toList());
   }
}
