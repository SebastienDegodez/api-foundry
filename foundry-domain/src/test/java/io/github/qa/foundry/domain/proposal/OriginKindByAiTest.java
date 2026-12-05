package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * Which origins an AI wrote (E1.8, E4.4): an AI's value, with or without a
 * skill, and no other, a masked value included.
 */
class OriginKindByAiTest {
   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"ai openai gpt-4o-mini|true",
         "ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2|true", "contract|false",
         "dictionary pastry-names.csv|false", "generators.format v1|false", "traffic masked|false", "reviewer|false",
         "something else|false"})
   void anAiWroteOnlyTheValuesOfItsOwnOrigins(String origin, boolean byAi) {
      assertEquals(byAi, OriginKind.of(origin).byAi());
   }
}
