package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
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
   private static final StepPattern ORDERS = new StepPattern("Claire commande un {name} taille {size}");
   private static final ScenarioLinker LINKER = new ScenarioLinker();

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"Commander une pâtisserie|commander-une-patisserie",
         "  Suivre -- une LIVRAISON ! |suivre-une-livraison", "Opéra à 2€|opera-a-2"})
   void aReferenceUsesTheNormalizedNameOfTheScenario(String name, String normalized) {
      assertEquals(FEATURE + "#" + normalized, ScenarioReference.of(FEATURE, name).text());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"''|scenario", "!!!|scenario", "注文する|注文する", "Заказ торта|заказ-торта"})
   void aScenarioWithoutLatinNameKeepsItsLettersAndAnUnnamedOneIsNamedScenario(String name, String normalized) {
      assertEquals(FEATURE + "#" + normalized, ScenarioReference.of(FEATURE, name).text());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"features/order.feature", "#commander", "features/order.feature#",
         "features/order.feature#!!!"})
   void aMappingReferenceWithoutFeatureOrScenarioNamesNone(String text) {
      assertEquals(Optional.empty(), ScenarioReference.parsed(text));
   }

   @Test
   void aMappingReferenceIsParsedAndNormalized() {
      assertEquals(new ScenarioReference("features/a#b.feature", "commander-un-eclair"),
            ScenarioReference.parse("features/a#b.feature#Commander un éclair"));
   }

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

   @Test
   void aStepPatternCapturesTheNamedParameters() {
      assertEquals(Optional.of(Map.of("name", "Paris-Brest", "size", "XL")),
            ORDERS.match("Claire commande un Paris-Brest taille XL"));
   }

   @Test
   void aStepPatternMatchesTheWholeStepOnly() {
      assertEquals(Optional.empty(), ORDERS.match("Puis Claire commande un Eclair taille M"));
      assertEquals(Optional.empty(),
            new StepPattern("Claire commande {int} éclairs").match("Claire commande 3 éclairs ce matin"));
      assertEquals(Optional.empty(), new StepPattern("Claire paie").match("Claire paie vite"));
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
   void theTagWinsOverTheReferenceAndThePattern() {
      Scenario tagged = Scenario.of(FEATURE, "Consulter", List.of("@operation:GET_/pastry/{name}"),
            List.of("Claire commande un Eclair taille M"), ScenarioRows.none());
      ScenarioMappings mappings = new ScenarioMappings(
            List.of(new ScenarioMappings.ReferenceMapping(tagged.reference(), ORDER)),
            List.of(new ScenarioMappings.PatternMapping(ORDERS, ORDER)));

      ScenarioCoverage coverage = LINKER.link(List.of(tagged), mappings, List.of(READ, ORDER));

      assertEquals(List.of(new ScenarioLink(tagged, READ, LinkOrigin.TAG, new LinkedHashMap<>())), coverage.links());
   }

   @Test
   void theReferenceWinsOverThePattern() {
      Scenario referenced = scenario("Commander", "Claire commande un Eclair taille M");
      ScenarioMappings mappings = new ScenarioMappings(
            List.of(new ScenarioMappings.ReferenceMapping(referenced.reference(), READ)),
            List.of(new ScenarioMappings.PatternMapping(ORDERS, ORDER)));

      ScenarioCoverage coverage = LINKER.link(List.of(referenced), mappings, List.of(READ, ORDER));

      assertEquals(List.of(new ScenarioLink(referenced, READ, LinkOrigin.REFERENCE, new LinkedHashMap<>())),
            coverage.links());
   }

   @Test
   void theFirstPatternOneOfItsStepsMatchesLinksAScenario() {
      Scenario scenario = Scenario.of(FEATURE, "Commander", List.of(),
            List.of("Claire ouvre la carte", "Claire commande un Eclair taille M"), ScenarioRows.none());
      ScenarioMappings mappings = new ScenarioMappings(List.of(),
            List.of(new ScenarioMappings.PatternMapping(new StepPattern("Claire paie"), READ),
                  new ScenarioMappings.PatternMapping(ORDERS, ORDER),
                  new ScenarioMappings.PatternMapping(new StepPattern("Claire ouvre {}"), READ)));

      ScenarioLink link = LINKER.link(List.of(scenario), mappings, List.of(READ, ORDER)).links().getFirst();

      assertEquals(ORDER, link.operation());
      assertEquals(LinkOrigin.PATTERN, link.origin());
      assertEquals(Map.of("name", "Eclair", "size", "M"), link.captured());
      assertEquals(new ScenarioTrace(scenario.reference(), LinkOrigin.PATTERN), link.trace());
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
