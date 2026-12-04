package io.github.qa.foundry.application.design.command;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AskedField;
import java.util.List;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The input of an AI call as the journal keeps it (§11 Audit, story #57 AC-03):
 * where each gap is, never its schema nor a value, and bounded.
 */
class AiCallInputTest {
   @Test
   void oneLinePerGapWithoutItsSchema() {
      assertEquals("POST /pastry request.body.price (price)\nPOST /pastry request.body.size (size)",
            AiCallInput.of(List.of(field("price"), field("size"))));
   }

   @Test
   void twentyLinesAtMostThenHowManyMore() {
      String input = AiCallInput.of(IntStream.range(0, 25).mapToObj(index -> field("f" + index)).toList());

      assertEquals(21, input.lines().count());
      assertEquals("… and 5 more", input.lines().toList().get(20));
      assertEquals(20,
            AiCallInput.of(IntStream.range(0, 20).mapToObj(index -> field("f" + index)).toList()).lines().count());
   }

   @Test
   void twoThousandCharactersAtMost() {
      String input = AiCallInput.of(
            List.of(new AskedField("POST /pastry", "request.body." + "a".repeat(3000), "a", "{\"type\":\"string\"}")));

      assertEquals(AiCallInput.LONGEST, input.length());
      assertTrue(input.endsWith("…"), input);
      String exactly = AiCallInput.of(List.of(new AskedField("P", "x".repeat(1994), "y", "{}")));
      assertEquals(AiCallInput.LONGEST, exactly.length());
      assertTrue(exactly.endsWith("(y)"), exactly);
   }

   private static AskedField field(String name) {
      return new AskedField("POST /pastry", "request.body." + name, name, "{\"type\":\"number\",\"maximum\":9}");
   }
}
