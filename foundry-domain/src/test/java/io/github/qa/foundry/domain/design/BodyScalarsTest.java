package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.List;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The scalars of an observed JSON body and their field (E4.7): bounded, never
 * failing on what the traffic sends.
 */
class BodyScalarsTest {

   @Test
   void readsEveryScalarWithItsDottedFieldWithoutArrayIndexes() {
      assertEquals(
            List.of(value("order.status", "SHIPPED"), value("order.total", "12.50"), value("order.paid", "true"),
                  value("order.lines.sku", "A-1"), value("order.lines.sku", "B-2"), value("order.lines.quantity", "-3"),
                  value("tags", "new"), value("ratio", "1e5")),
            BodyScalars.of("{\"order\":{\"status\":\"SHIPPED\",\"total\":12.50,\"paid\":true,\"note\":null,"
                  + "\"lines\":[{\"sku\":\"A-1\"},{\"sku\":\"B-2\",\"quantity\":-3}]},\"tags\":[\"new\"],"
                  + "\"ratio\":1e5,\"empty\":{}}"));
   }

   @Test
   void readsTheObjectsOfARootArrayAndDecodesEscapes() {
      assertEquals(List.of(value("status", "PAID"), value("name", "Éclair \"choco\"")),
            BodyScalars.of(" [{\"status\":\"PAID\"},{\"name\":\"\\u00c9clair \\\"choco\\\"\"}] "));
   }

   @Test
   void readsNothingOfABodyThatIsNotAJsonObjectOrArray() {
      assertEquals(List.of(), BodyScalars.of("\"SHIPPED\""));
      assertEquals(List.of(), BodyScalars.of("hello"));
      assertEquals(List.of(), BodyScalars.of(""));
      assertEquals(List.of(), BodyScalars.of("{\"a\": abc}"));
      assertEquals(List.of(), BodyScalars.of("{\"a\":\"\\uZZZZ\"}"));
      assertEquals(List.of(), BodyScalars.of("{\"a\":\"open"));
   }

   @Test
   void skipsAFieldOrAValueOutOfShape() {
      assertEquals(List.of(value("b", "kept")),
            BodyScalars.of("{\"a/b\":\"x\",\"c d\":\"y\",\"b\":\"kept\",\"e\":\"\"}"));
   }

   @Test
   void readsNoBodyOverItsLimit() {
      String filler = "x".repeat(BodyReader.LONGEST);
      assertEquals(List.of(), BodyScalars.of("{\"a\":\"" + filler + "\"}"));
   }

   @Test
   void readsNoValueNestedBeyondItsDepth() {
      String deepest = "{\"a\":".repeat(BodyScalars.DEEPEST) + "\"kept\"" + "}".repeat(BodyScalars.DEEPEST);
      String deeper = "{\"a\":".repeat(BodyScalars.DEEPEST + 1) + "\"lost\"" + "}".repeat(BodyScalars.DEEPEST + 1);
      assertEquals(1, BodyScalars.of(deepest).size());
      assertEquals(List.of(), BodyScalars.of(deeper));
   }

   @Test
   void readsAtMostItsNumberOfScalars() {
      String many = IntStream.range(0, BodyScalars.MOST + 5).mapToObj(index -> "\"" + index + "\"")
            .collect(Collectors.joining(",", "{\"codes\":[", "]}"));
      List<TrafficValue> read = BodyScalars.of(many);
      assertEquals(BodyScalars.MOST, read.size());
      assertEquals(value("codes", String.valueOf(BodyScalars.MOST - 1)), read.getLast());
   }

   private static TrafficValue value(String field, String value) {
      return new TrafficValue(field, value);
   }
}
