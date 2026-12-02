package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.util.ArrayList;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * A dictionary names its field and holds a value (teamcontext.md § Value
 * objects) — branch_unreachable_via_AC row of the test plan.
 */
class TeamDictionaryTest {
   private static final DictionaryName CITIES = new DictionaryName("cities.yaml");

   @ParameterizedTest
   @NullSource
   @ValueSource(strings = {"", "  "})
   void aDictionaryWithoutFieldIsNotReadable(String field) {
      DictionaryNotReadable refusal = assertThrows(DictionaryNotReadable.class,
            () -> new TeamDictionary(CITIES, field, List.of("Paris")));

      assertEquals(CITIES, refusal.name());
   }

   @Test
   void aDictionaryWithoutValueIsNotReadable() {
      assertThrows(DictionaryNotReadable.class, () -> new TeamDictionary(CITIES, "city", List.of()));
   }

   @Test
   void itsValuesDoNotChangeWithTheListItWasGiven() {
      List<String> values = new ArrayList<>(List.of("Paris"));
      TeamDictionary cities = new TeamDictionary(CITIES, "city", values);
      values.add("Lyon");

      assertEquals(List.of("Paris"), cities.values());
   }
}
