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
         "microcks expression|expression Microcks, évaluée à chaque fois que Microcks sert l'exemple|Microcks expression, evaluated each time Microcks serves the example"})
   void eachOriginReadsInTheChosenLanguage(String origin, String french, String english) {
      assertEquals(french, OriginText.of(origin, Language.FRENCH));
      assertEquals(english, OriginText.of(origin, Language.ENGLISH));
   }
}
