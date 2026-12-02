package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * Value resolution order of the nominal example (PRD §9, rank 1) and choice of
 * its response: branches no scenario of story #23 reaches, since its contracts
 * declare an example for every response (branch_unreachable_via_AC).
 */
class NominalExampleDesignerTest {
   private static final OperationKey READ_PASTRY = new OperationKey("GET /pastry/{name}");

   static Stream<Arguments> responseBodies() {
      SchemaSpec name = leaf("string", "\"Millefeuille\"", List.of());
      SchemaSpec size = leaf("string", null, List.of("\"S\"", "\"M\""));
      SchemaSpec unknown = leaf("string", null, List.of());
      Map<String, SchemaSpec> properties = new LinkedHashMap<>();
      properties.put("name", name);
      properties.put("size", size);
      properties.put("comment", unknown);
      properties.put("we\"ird\\", name);
      SchemaSpec pastry = new SchemaSpec("object", null, List.of(), null, properties, List.of(), null);
      return Stream.of(
            Arguments.of("declared example first", pastry, Map.of("example", "{\"name\":\"Eclair\"}"),
                  Optional.of("{\"name\":\"Eclair\"}")),
            Arguments.of("schema example", name, Map.of(), Optional.of("\"Millefeuille\"")),
            Arguments.of("first enumerated value", size, Map.of(), Optional.of("\"S\"")),
            Arguments.of("object of its resolved properties", pastry, Map.of(),
                  Optional.of("{\"name\":\"Millefeuille\",\"size\":\"S\",\"we\\\"ird\\\\\":\"Millefeuille\"}")),
            Arguments.of("array of its item", array(size), Map.of(), Optional.of("[\"S\"]")),
            Arguments.of("empty array when its item has no value", array(unknown), Map.of(), Optional.of("[]")),
            Arguments.of("no body when nothing resolves", unknown, Map.of(), Optional.empty()),
            Arguments.of("no body without schema", null, Map.of(), Optional.empty()));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("responseBodies")
   void resolvesTheResponseBodyInTheOrderOfPrdRankOne(String rule, SchemaSpec schema, Map<String, String> declared,
         Optional<String> expectedBody) {
      ContractOperation operation = new ContractOperation(READ_PASTRY, Map.of(), Optional.empty(),
            List.of(new ResponseSpec("200", "application/json", schema, declared)));

      assertEquals(expectedBody.map(ExampleValue::new), onlyExample(operation).response().body());
   }

   static Stream<Arguments> nominalResponses() {
      return Stream.of(Arguments.of(List.of("404", "201", "200"), List.of("201")),
            Arguments.of(List.of("default", "204"), List.of("204")), Arguments.of(List.of("400", "500"), List.of()));
   }

   @ParameterizedTest(name = "{0} gives {1}")
   @MethodSource("nominalResponses")
   void takesTheFirstDeclaredSuccessResponse(List<String> declaredStatuses, List<String> nominalStatuses) {
      ContractOperation operation = new ContractOperation(READ_PASTRY, Map.of(), Optional.empty(), declaredStatuses
            .stream().map(status -> new ResponseSpec(status, "application/json", null, Map.of())).toList());

      List<String> statuses = new NominalExampleDesigner()
            .design(new RestContract("API Pastry", "2.0", List.of(operation), List.of())).stream()
            .map(example -> example.response().status()).toList();

      assertEquals(nominalStatuses, statuses);
   }

   @Test
   void resolvesTheRequestParametersAndBodyLikeTheResponse() {
      Map<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name", leaf("string", "\"Millefeuille\"", List.of()));
      parameters.put("unknown", leaf("string", null, List.of()));
      parameters.put("size", leaf("string", null, List.of("\"L\"")));
      ContractOperation operation = new ContractOperation(new OperationKey("PATCH /pastry/{name}"), parameters,
            Optional.of(leaf("object", "{\"price\":4.6}", List.of())),
            List.of(new ResponseSpec("200", "application/json", null, Map.of())));

      ExampleRequest request = onlyExample(operation).request();

      assertEquals(List.of("name", "size"), List.copyOf(request.parameters().keySet()));
      assertEquals(List.of(new ExampleValue("\"Millefeuille\""), new ExampleValue("\"L\"")),
            List.copyOf(request.parameters().values()));
      assertEquals(Optional.of(new ExampleValue("{\"price\":4.6}")), request.body());
   }

   private static Example onlyExample(ContractOperation operation) {
      return new NominalExampleDesigner().design(new RestContract("API Pastry", "2.0", List.of(operation), List.of()))
            .stream().findFirst().orElseThrow();
   }

   private static SchemaSpec leaf(String type, String example, List<String> enumeration) {
      return new SchemaSpec(type, null, enumeration, example, Map.of(), List.of(), null);
   }

   private static SchemaSpec array(SchemaSpec items) {
      return new SchemaSpec("array", null, List.of(), null, Map.of(), List.of(), items);
   }
}
