package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The links of story #18 (E1.3, PRD §14): the stable scenario reference, the
 * step patterns, and the order tag > reference > pattern with orphans and
 * uncovered scenarios.
 */
class ScenarioLinkerTest {
   private static final String FEATURE = "features/order-flow.feature";
   private static final OperationKey ORDER = new OperationKey("POST /orders");
   private static final OperationKey READ = new OperationKey("GET /pastry/{name}");
   private static final ScenarioLinker LINKER = new ScenarioLinker();

   @Test
   void aReferenceNamesAFeatureAndAScenario() {
      assertThrows(IllegalArgumentException.class, () -> ScenarioReference.parse("features/order.feature"));
      assertThrows(IllegalArgumentException.class, () -> new ScenarioReference(" ", "name"));
      assertThrows(IllegalArgumentException.class, () -> new ScenarioReference(FEATURE, ""));
      assertThrows(IllegalArgumentException.class, () -> new ScenarioReference(null, "name"));
      assertThrows(IllegalArgumentException.class, () -> new ScenarioReference(FEATURE, null));
   }

   @Test
   void theOperationTagNamesTheVerbAndThePath() {
      Scenario tagged = Scenario.of(FEATURE, "Consulter", List.of("@smoke", "@operation:GET_/pastry/{name}"), List.of(),
            ScenarioRows.none());

      assertEquals(Optional.of(READ), tagged.taggedOperation());
      assertEquals(Optional.empty(), scenario("Sans tag", "Claire attend").taggedOperation());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"Claire commande {int} éclairs|Claire commande 3 éclairs|true",
         "Claire commande {int} éclairs|Claire commande trois éclairs|false",
         "Claire paie {float} euros|Claire paie 4.40 euros|true", "Claire paie {float} euros|Claire paie x euros|false",
         "Claire choisit {word}|Claire choisit Eclair|true", "Claire choisit {word}|Claire choisit un éclair|false",
         "Claire écrit {string}|Claire écrit \"merci\"|true", "Claire écrit {string}|Claire écrit merci|false",
         "Claire dit {}|Claire dit bonjour à tous|true", "Claire (paie) [vite]|Claire (paie) [vite]|true"})
   void theAnonymousTypesCaptureWithoutNamingAField(String expression, String step, boolean matches) {
      Optional<SequencedMap<String, String>> captured = new StepPattern(expression).match(step);

      assertEquals(matches ? Optional.of(Map.of()) : Optional.empty(), captured);
   }

   @Test
   void aStepPatternHasAnExpression() {
      assertThrows(IllegalArgumentException.class, () -> new StepPattern(" "));
      assertThrows(IllegalArgumentException.class, () -> new StepPattern(null));
   }

   @Test
   void aScenarioLinkedToAnOperationTheContractLacksIsUncovered() {
      Scenario tagged = Scenario.of(FEATURE, "Annuler", List.of("@operation:DELETE_/orders/{id}"), List.of(),
            ScenarioRows.none());
      Scenario alone = scenario("Suivre une livraison", "Claire suit sa livraison");

      ScenarioCoverage coverage = LINKER.link(List.of(tagged, alone), new ScenarioMappings(List.of(), List.of()),
            List.of(ORDER));

      assertEquals(new ScenarioCoverage(List.of(), List.of(), List.of(tagged.reference(), alone.reference())),
            coverage);
   }

   @Test
   void theStepsOfTheBackgroundLinkNoScenarioItsOwnStepsDo() {
      OperationKey pay = new OperationKey("POST /orders/{orderId}/payments");
      Scenario paying = Scenario.of(FEATURE, "Payer une commande", List.of(),
            new ScenarioSteps(List.of("Claire crée une commande"), List.of("Claire paie la commande")),
            ScenarioRows.none());
      Scenario waiting = Scenario.of(FEATURE, "Attendre", List.of(),
            new ScenarioSteps(List.of("Claire crée une commande"), List.of("Claire attend")), ScenarioRows.none());
      ScenarioMappings mappings = new ScenarioMappings(List.of(),
            List.of(new ScenarioMappings.PatternMapping(new StepPattern("Claire crée une commande"), ORDER),
                  new ScenarioMappings.PatternMapping(new StepPattern("Claire paie la commande"), pay)));

      ScenarioCoverage coverage = LINKER.link(List.of(paying, waiting), mappings, List.of(ORDER, pay));

      assertEquals(List.of(pay), coverage.links().stream().map(ScenarioLink::operation).toList());
      assertEquals(List.of(waiting.reference()), coverage.uncoveredScenarios());
      assertEquals(List.of("Claire crée une commande", "Claire paie la commande"), paying.run());
   }

   @Test
   void aReferenceIntoAGivenFeatureThatNamesNoScenarioIsAnOrphanOnce() {
      ScenarioReference renamed = ScenarioReference.of(FEATURE, "Annuler une commande");
      ScenarioReference otherFile = ScenarioReference.of("features/pastry.feature", "Commander un millefeuille");
      Scenario existing = scenario("Annuler la commande", "Claire annule");
      ScenarioMappings mappings = new ScenarioMappings(List.of(new ScenarioMappings.ReferenceMapping(renamed, ORDER),
            new ScenarioMappings.ReferenceMapping(renamed, READ),
            new ScenarioMappings.ReferenceMapping(otherFile, READ),
            new ScenarioMappings.ReferenceMapping(existing.reference(), ORDER)), List.of());

      ScenarioCoverage coverage = LINKER.link(List.of(existing), mappings, List.of(ORDER));

      assertEquals(List.of(renamed), coverage.orphanReferences());
      assertEquals(List.of(), coverage.uncoveredScenarios());
   }

   private static Scenario scenario(String name, String step) {
      return Scenario.of(FEATURE, name, List.of(), List.of(step), ScenarioRows.none());
   }
}
