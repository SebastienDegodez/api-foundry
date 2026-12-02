package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * Splitting a declared example into its members or elements, and writing a JSON
 * string: branch_unreachable_via_AC of the test plan.
 */
class JsonTextTest {

   @Test
   void anObjectGivesItsMembersInOrderEachAsJson() {
      ExampleValue pastry = new ExampleValue(
            " { \"name\" : \"Mille, \\\"feuille\\\"\", \"price\":4.4, \"tags\":[\"a\",{\"b\":[1,2]}], "
                  + "\"size\":{\"unit\":\"cm\"}, \"note\":null }");

      Map<String, ExampleValue> members = JsonText.members(pastry).orElseThrow();

      assertEquals(List.of("name", "price", "tags", "size", "note"), List.copyOf(members.keySet()));
      assertEquals(new ExampleValue("\"Mille, \\\"feuille\\\"\""), members.get("name"));
      assertEquals(new ExampleValue("4.4"), members.get("price"));
      assertEquals(new ExampleValue("[\"a\",{\"b\":[1,2]}]"), members.get("tags"));
      assertEquals(new ExampleValue("{\"unit\":\"cm\"}"), members.get("size"));
      assertEquals(new ExampleValue("null"), members.get("note"));
   }

   @Test
   void aMemberNameIsUnescaped() {
      ExampleValue escaped = new ExampleValue(
            "{\"a\\\"b\":1,\"c\\\\d\":2,\"e\\nf\\tg\\rh\\bi\\fj\":3,\"\\u00e9t\\u00E9\":4,\"k\\/l\":5}");

      assertEquals(List.of("a\"b", "c\\d", "e\nf\tg\rh\bi\fj", "été", "k/l"),
            List.copyOf(JsonText.members(escaped).orElseThrow().keySet()));
   }

   @Test
   void anArrayGivesItsElementsInOrder() {
      ExampleValue pastries = new ExampleValue("[ {\"name\":\"a]b\"}, [1, 2], 3 , \"x,y\" ]");

      assertEquals(Optional.of(List.of(new ExampleValue("{\"name\":\"a]b\"}"), new ExampleValue("[1, 2]"),
            new ExampleValue("3"), new ExampleValue("\"x,y\""))), JsonText.elements(pastries));
   }

   @Test
   void emptyContainersHaveNoMemberAndNoElement() {
      assertEquals(Optional.of(Map.of()), JsonText.members(new ExampleValue(" { } ")).map(Map::copyOf));
      assertEquals(Optional.of(List.of()), JsonText.elements(new ExampleValue("[ ]")));
   }

   @Test
   void aValueOfAnotherKindHasNoMemberOrElement() {
      assertEquals(Optional.empty(), JsonText.members(new ExampleValue("[1]")));
      assertEquals(Optional.empty(), JsonText.elements(new ExampleValue("{\"a\":1}")));
      assertEquals(Optional.empty(), JsonText.members(new ExampleValue("")));
   }

   @Test
   void aTextIsQuotedWithItsQuotesBackslashesAndControlsEscaped() {
      assertEquals("\"Léa \\\"L\\\\D\\\" \\u000a\\u0009 ~\"", JsonText.quoted("Léa \"L\\D\" \n\t ~"));
      assertEquals("\"\"", JsonText.quoted(""));
   }
}
