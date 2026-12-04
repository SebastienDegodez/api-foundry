package io.github.qa.foundry.app.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.Language;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * Each kind of origin the core writes (E1.8) reads in the person's language
 * (E1.21), its detail kept as written.
 */
class OriginTextTest {
   @ParameterizedTest(name = "{0} reads {1} and {2}")
   @CsvSource(delimiter = '|', value = {"contract|contrat|contract",
         "dictionary pastry-names.csv|dictionnaire pastry-names.csv|dictionary pastry-names.csv",
         "gherkin features/pastry.feature#commander|scénario features/pastry.feature#commander|scenario features/pastry.feature#commander",
         "generators.format v1|générateur generators.format v1|generator generators.format v1",
         "technique boundary.values v1|fixé par la technique boundary.values v1|set by technique boundary.values v1",
         "dispatch key|clé de dispatch Microcks|Microcks dispatch key",
         "arazzo $steps.create.outputs.orderId|fixé par le workflow Arazzo : $steps.create.outputs.orderId|stated by the Arazzo workflow: $steps.create.outputs.orderId",
         "microcks expression|expression Microcks, évaluée à chaque fois que Microcks sert l'exemple|Microcks expression, evaluated each time Microcks serves the example",
         "ai copilot-cli gpt-4.1|proposé par l'IA copilot-cli gpt-4.1|suggested by the AI copilot-cli gpt-4.1"})
   void eachOriginReadsInTheChosenLanguage(String origin, String french, String english) {
      assertEquals(french, OriginText.of(origin, Language.FRENCH));
      assertEquals(english, OriginText.of(origin, Language.ENGLISH));
   }

   @ParameterizedTest(name = "{0} is of kind {1}")
   @CsvSource(delimiter = '|', value = {"ai copilot-cli gpt-4.1|ai", "generators.format v1|generator",
         "arazzo ORD-7|arazzo", "airline-codes|generator"})
   void anAiOriginIsOfItsOwnKind(String origin, String kind) {
      assertEquals(kind, OriginText.kind(origin));
   }
}
