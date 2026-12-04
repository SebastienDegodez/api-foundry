package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.Schemas.enumerated;
import static io.github.qa.foundry.domain.design.Schemas.object;
import static io.github.qa.foundry.domain.design.Schemas.scalar;
import static io.github.qa.foundry.domain.design.Schemas.withExample;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * One example per state of the resource a {@code GET} reads, with the technique
 * « transitions d'états » (E3.5, §8 {@code state.transitions v1}).
 */
class StateExampleDesignerTest {
   private static final MediaType JSON = new MediaType("application/json");
   private static final ValueResolution RESOLUTION = ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE,
         ValueLanguage.FR, new SeededDrawSource());
   private static final RequestSpec NO_REQUEST = new RequestSpec(ParameterSpecs.none(), Optional.empty());

   private final StateExampleDesigner designer = new StateExampleDesigner();

   @Test
   void aReadGivesOneExamplePerStateEachTracedToTheTechnique() {
      List<Example> examples = design("GET /orders/{orderId}", order("status", "PENDING", "PAID", "SHIPPED"));

      assertEquals(List.of("state.transitions status PENDING", "state.transitions status PAID",
            "state.transitions status SHIPPED"), examples.stream().map(Example::name).toList());
      assertEquals(
            List.of("{\"id\":\"ORD-1\",\"status\":\"PENDING\"}", "{\"id\":\"ORD-1\",\"status\":\"PAID\"}",
                  "{\"id\":\"ORD-1\",\"status\":\"SHIPPED\"}"),
            examples.stream().map(StateExampleDesignerTest::body).toList());
      assertEquals(Technique.STATE_TRANSITIONS, examples.getFirst().technique());
      assertEquals(Optional.of(StateTransitionsV1.ALGORITHM), examples.getFirst().algorithm());
      assertEquals(List.of("technique state.transitions v1"),
            examples.getFirst().values().values().stream()
                  .filter(trace -> trace.path().text().equals("response.body.status"))
                  .map(trace -> trace.origin().source()).toList());
   }

   @Test
   void aFieldEndingWithStateOrStatusIsAStateFieldAndTheFirstWins() {
      assertEquals(List.of("state.transitions orderState OPEN", "state.transitions orderState CLOSED"),
            names(design("GET /orders", object("orderState", enumerated("string", "\"OPEN\"", "\"CLOSED\""),
                  "paymentStatus", enumerated("string", "\"DUE\"")))));
   }

   @Test
   void anythingElseGivesNoExample() {
      assertEquals(List.of(), design("POST /orders", order("status", "PENDING", "PAID")));
      assertEquals(List.of(), design("GET /orders/{orderId}", order("statusCode", "PENDING", "PAID")));
      assertEquals(List.of(), design("GET /orders/{orderId}",
            object("id", withExample("string", null, "\"ORD-1\""), "status", scalar("string"))));
      assertEquals(List.of(), design("GET /orders/{orderId}", object("order", order("status", "PENDING", "PAID"))));
      assertEquals(List.of(), design("GET /orders", "404", order("status", "GONE")));
   }

   @Test
   void aStateTheEnumerationRepeatsGivesOneExample() {
      assertEquals(List.of("state.transitions status PENDING", "state.transitions status PAID"),
            names(design("GET /orders/{orderId}", order("status", "PENDING", "PAID", "PAID", "PENDING"))));
      assertEquals(1, design("GET /orders", object("status", Schemas.enumerated("integer", "1", "1"))).size());
   }

   @Test
   void atMostOneHundredStates() {
      String[] states = IntStream.range(0, 101).mapToObj(index -> "\"S" + index + "\"").toArray(String[]::new);

      List<Example> examples = design("GET /orders", object("status", enumerated("string", states)));

      assertEquals(ContractOperation.MOST_STATES, examples.size());
      assertEquals("state.transitions status S99", examples.getLast().name());
   }

   private List<Example> design(String key, SchemaSpec body) {
      return design(key, "200", body);
   }

   private List<Example> design(String key, String status, SchemaSpec body) {
      return designer.design(
            new ContractOperation(new OperationKey(key), new OperationSpec(NO_REQUEST,
                  new ResponseSpecs(List.of(new ResponseSpec(status,
                        Optional.of(
                              new DeclaredContent(JSON, new BodySpec(Optional.of(body), DeclaredExamples.none())))))))),
            RESOLUTION).examples().stream().toList();
   }

   private static SchemaSpec order(String field, String... states) {
      return object("id", withExample("string", null, "\"ORD-1\""), field,
            enumerated("string", Arrays.stream(states).map(state -> "\"" + state + "\"").toArray(String[]::new)));
   }

   private static List<String> names(List<Example> examples) {
      return examples.stream().map(Example::name).toList();
   }

   private static String body(Example example) {
      return example.response().payload().flatMap(Payload::body).map(ExampleValue::text).orElse("");
   }
}
