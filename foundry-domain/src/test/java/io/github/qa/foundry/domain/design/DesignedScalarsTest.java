package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import org.junit.jupiter.api.Test;

/**
 * The scalar values of a designed example, read as those of a named example of
 * the contract (E3.8): parameters by name, success body by JSON pointer.
 */
class DesignedScalarsTest {
   @Test
   void readsTheParametersByNameAndTheBodyByPointerObjectsOnly() {
      SequencedMap<String, ExampleValue> parameters = new LinkedHashMap<>();
      parameters.put("orderId", new ExampleValue("\"ORD-1\""));
      String nested = "{\"a\":".repeat(DesignedScalars.DEEPEST + 1) + "1" + "}".repeat(DesignedScalars.DEEPEST + 1);

      NamedExample scalars = DesignedScalars.of(example(parameters,
            "{\"id\":\"ORD-1\",\"a/b~\":{\"c\":true},\"items\":[1,2],\"total\":12.5,\"q\\\"t\":\"x\",\"deep\":" + nested
                  + "}"));

      assertEquals("read", scalars.name());
      assertEquals(Map.of("orderId", "ORD-1"), scalars.scalars().parameters());
      assertEquals("ORD-1", scalars.scalars().body().get("/id"));
      assertEquals("true", scalars.scalars().body().get("/a~1b~0/c"));
      assertEquals("12.5", scalars.scalars().body().get("/total"));
      assertEquals("x", scalars.scalars().body().get("/q\"t"));
      assertEquals(null, scalars.scalars().body().get("/items"));
      assertEquals(4, scalars.scalars().body().size(), scalars.scalars().body().toString());
   }

   @Test
   void aResponseWithoutBodyHoldsNoScalar() {
      Example empty = new Example(new ExampleKey(new OperationKey("DELETE /orders"), new ExampleName("gone")),
            ExampleLabel.of(Technique.ARAZZO),
            new ExampleExchange(new ExampleRequest(new ExampleParameters(new LinkedHashMap<>()), Optional.empty()),
                  new ExampleResponse("204", Optional.empty())));

      assertEquals(Map.of(), DesignedScalars.of(empty).scalars().body());
   }

   private static Example example(SequencedMap<String, ExampleValue> parameters, String body) {
      return new Example(new ExampleKey(new OperationKey("GET /orders/{orderId}"), new ExampleName("read")),
            ExampleLabel.of(Technique.ARAZZO),
            new ExampleExchange(new ExampleRequest(new ExampleParameters(parameters), Optional.empty()),
                  new ExampleResponse("200", Optional
                        .of(new Payload(new MediaType("application/json"), Optional.of(new ExampleValue(body)))))));
   }
}
