package io.github.qa.foundry.infrastructure.gherkin;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.Scenario;
import io.github.qa.foundry.domain.design.ScenarioRows;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import org.junit.jupiter.api.Test;

/** The Anti-Corruption Layer over io.cucumber:gherkin (story #18). */
class CucumberScenarioReaderTest {
   private static final String PATH = "features/pastry.feature";
   private final CucumberScenarioReader reader = new CucumberScenarioReader();

   @Test
   void readsScenariosOutlinesAndRulesWithTheirTagsStepsAndRows() {
      List<Scenario> scenarios = reader.read(new FeatureDocument(PATH, """
            @pastry
            Feature: Pâtisseries

              @operation:GET_/pastry/{name}
              Scenario: Consulter un millefeuille
                When Claire consulte le millefeuille

              Scenario Outline: Commander une pâtisserie
                When Claire commande un <name> taille <size>

                Examples:
                  | name   | size |
                  | Eclair | M    |

              Rule: Livraison
                Scenario: Suivre une livraison
                  When Claire suit sa livraison
            """));

      SequencedMap<String, String> row = new LinkedHashMap<>();
      row.put("name", "Eclair");
      row.put("size", "M");
      assertEquals(
            List.of(
                  new Scenario(
                        Scenario.of(PATH, "Consulter un millefeuille", List.of(), List.of(), ScenarioRows.none())
                              .reference(),
                        "Consulter un millefeuille", Optional.of(new OperationKey("GET /pastry/{name}")),
                        List.of("Claire consulte le millefeuille"), ScenarioRows.none()),
                  Scenario.of(PATH, "Commander une pâtisserie", List.of(),
                        List.of("Claire commande un <name> taille <size>"), new ScenarioRows(List.of(row))),
                  Scenario.of(PATH, "Suivre une livraison", List.of(), List.of("Claire suit sa livraison"),
                        ScenarioRows.none())),
            scenarios);
   }

   @Test
   void aScenarioOfARuleInheritsTheRuleTagsAndAnUnnamedScenarioIsRead() {
      List<Scenario> scenarios = reader.read(new FeatureDocument(PATH, """
            Feature: Pâtisseries

              Scenario:
                When Claire attend

              @operation:GET_/pastry/{name}
              Rule: Consultation
                Scenario: Consulter un éclair
                  When Claire consulte l'éclair
            """));

      assertEquals(List.of(Optional.empty(), Optional.of(new OperationKey("GET /pastry/{name}"))),
            scenarios.stream().map(Scenario::taggedOperation).toList());
      assertEquals(List.of("features/pastry.feature#scenario", "features/pastry.feature#consulter-un-eclair"),
            scenarios.stream().map(scenario -> scenario.reference().text()).toList());
   }

   @Test
   void aDocumentGherkinCannotParseHoldsNoScenario() {
      assertEquals(List.of(), reader.read(new FeatureDocument(PATH, "pas du Gherkin\n  Scenario sans deux-points")));
   }
}
