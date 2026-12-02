package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * Value resolution order of the nominal example (PRD §9, rank 1) and choice of
 * its response: branches no scenario of story #23 reaches, since its contracts
 * declare an example for every response.
 */
class NominalExampleDesignerTest {
   private static final OperationKey READ_PASTRY = new OperationKey("GET /pastry/{name}");
   private static final MediaType JSON = new MediaType("application/json");
   private static final RequestSpec NO_REQUEST = new RequestSpec(ParameterSpecs.none(), Optional.empty());
   private static final ValueResolution COMPLETE = ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE,
         ValueLanguage.FR, new SeededDrawSource());

   static Stream<Arguments> responseBodies() {
      SchemaSpec name = leaf("string", "\"Millefeuille\"");
      SchemaSpec size = leaf("string", null, "\"S\"", "\"M\"");
      SchemaSpec unknown = leaf("string", null);
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      properties.put("name", name);
      properties.put("size", size);
      properties.put("comment", unknown);
      properties.put("we\"ird\\", name);
      SchemaSpec pastry = new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(properties, List.of("name")), Optional.empty())));
      return Stream.of(
            Arguments.of("declared example first", Optional.of(pastry), declared("{\"name\":\"Eclair\"}"),
                  Optional.of("{\"name\":\"Eclair\"}")),
            Arguments.of("schema example", Optional.of(name), DeclaredExamples.none(), Optional.of("\"Millefeuille\"")),
            Arguments.of("first enumerated value", Optional.of(size), DeclaredExamples.none(), Optional.of("\"S\"")),
            Arguments.of("object of its resolved properties", Optional.of(pastry), DeclaredExamples.none(),
                  Optional.of("{\"name\":\"Millefeuille\",\"size\":\"S\",\"we\\\"ird\\\\\":\"Millefeuille\"}")),
            Arguments.of("array of its item", Optional.of(array(size)), DeclaredExamples.none(),
                  Optional.of("[\"S\"]")),
            Arguments.of("empty array when its item has no value", Optional.of(array(unknown)), DeclaredExamples.none(),
                  Optional.of("[]")),
            Arguments.of("empty array without item",
                  Optional.of(new SchemaSpec(DeclaredValues.none(),
                        new SchemaStructure(SchemaType.of("array"), SchemaMembers.none()))),
                  DeclaredExamples.none(), Optional.of("[]")),
            Arguments.of("no body when nothing resolves", Optional.of(unknown), DeclaredExamples.none(),
                  Optional.empty()),
            Arguments.of("no body without schema", Optional.empty(), DeclaredExamples.none(), Optional.empty()),
            Arguments.of("declared example alone without schema", Optional.empty(), declared("{\"name\":\"Eclair\"}"),
                  Optional.of("{\"name\":\"Eclair\"}")));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("responseBodies")
   void resolvesTheResponseBodyInTheOrderOfPrdRankOne(String rule, Optional<SchemaSpec> schema,
         DeclaredExamples declared, Optional<String> expectedBody) {
      ContractOperation operation = operation(READ_PASTRY, NO_REQUEST,
            new ResponseSpec("200", Optional.of(new DeclaredContent(JSON, new BodySpec(schema, declared)))));

      Optional<Payload> payload = onlyExample(operation).response().payload();

      assertEquals(Optional.of(JSON), payload.map(Payload::mediaType));
      assertEquals(expectedBody.map(ExampleValue::new), payload.flatMap(Payload::body));
   }

   @Test
   void aDeclaredExampleWithoutSchemaIsTracedToTheContract() {
      ContractOperation operation = operation(READ_PASTRY, NO_REQUEST, new ResponseSpec("200",
            Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.empty(), declared("{\"name\":\"Eclair\"}"))))));

      assertEquals(List.of(new ValueTrace(new ValuePath("response.body"), new ExampleValue("{\"name\":\"Eclair\"}"),
            ValueOrigin.contract())), onlyExample(operation).values().values());
   }

   @Test
   void hasNoPayloadWhenTheResponseDeclaresNoContent() {
      ContractOperation operation = operation(READ_PASTRY, NO_REQUEST, new ResponseSpec("204", Optional.empty()));

      assertEquals(new ExampleResponse("204", Optional.empty()), onlyExample(operation).response());
   }

   @Test
   void resolvesAnObjectWithoutPropertiesToAnEmptyObject() {
      SchemaSpec empty = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("object"), SchemaMembers.none()));
      ContractOperation operation = operation(READ_PASTRY, NO_REQUEST, new ResponseSpec("200",
            Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(empty), DeclaredExamples.none())))));

      Optional<Payload> payload = onlyExample(operation).response().payload();

      assertEquals(Optional.of(new ExampleValue("{}")), payload.flatMap(Payload::body));
   }

   static Stream<Arguments> nominalResponses() {
      return Stream.of(Arguments.of(List.of("404", "201", "200"), List.of("201")),
            Arguments.of(List.of("default", "204"), List.of("204")), Arguments.of(List.of("400", "500"), List.of()));
   }

   @ParameterizedTest(name = "{0} gives {1}")
   @MethodSource("nominalResponses")
   void takesTheFirstDeclaredSuccessResponse(List<String> declaredStatuses, List<String> nominalStatuses) {
      ContractOperation operation = operation(READ_PASTRY, NO_REQUEST, declaredStatuses.stream()
            .map(status -> new ResponseSpec(status, Optional.empty())).toArray(ResponseSpec[]::new));

      List<String> statuses = new NominalExampleDesigner().design(contract(operation), COMPLETE).examples().stream()
            .map(example -> example.response().status()).toList();

      assertEquals(nominalStatuses, statuses);
   }

   @Test
   void namesEachExampleAfterItsOperationAndTechnique() {
      OperationKey listPastries = new OperationKey("GET /pastry");

      List<String> names = new NominalExampleDesigner()
            .design(contract(operation(listPastries, NO_REQUEST, new ResponseSpec("200", Optional.empty())),
                  operation(READ_PASTRY, NO_REQUEST, new ResponseSpec("200", Optional.empty()))), COMPLETE)
            .examples().stream()
            .map(example -> example.operation().value() + " " + example.technique() + " " + example.name()).toList();

      assertEquals(List.of("GET /pastry NOMINAL nominal", "GET /pastry/{name} NOMINAL nominal"), names);
   }

   @Test
   void resolvesTheRequestParametersAndBodyLikeTheResponse() {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name", leaf("string", "\"Millefeuille\""));
      parameters.put("unknown", leaf("string", null));
      parameters.put("size", leaf("string", null, "\"L\""));
      ContractOperation operation = operation(new OperationKey("PATCH /pastry/{name}"),
            new RequestSpec(new ParameterSpecs(parameters), Optional.of(leaf("object", "{\"price\":4.6}"))),
            new ResponseSpec("200", Optional.empty()));

      ExampleRequest request = onlyExample(operation).request();

      List<String> resolved = new ArrayList<>();
      request.parameters().forEach((name, value) -> resolved.add(name + "=" + value.json()));
      assertEquals(List.of("name=\"Millefeuille\"", "size=\"L\""), resolved);
      assertFalse(request.parameters().isEmpty());
      assertTrue(onlyExample(operation(READ_PASTRY, NO_REQUEST, new ResponseSpec("200", Optional.empty()))).request()
            .parameters().isEmpty());
      assertEquals(Optional.of(new ExampleValue("{\"price\":4.6}")), request.body());
   }

   @Test
   void aRequiredOnlyExampleKeepsTheRequiredMembersOfTheObjectExampleTheContractDeclares() {
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      properties.put("name", leaf("string", null));
      properties.put("price", leaf("number", null));
      properties.put("description", leaf("string", null));
      SchemaSpec pastry = new SchemaSpec(
            new DeclaredValues(
                  Optional.of(new ExampleValue("{\"name\":\"Eclair\",\"price\":2.5,\"description\":\"x\"}")),
                  EnumeratedValues.none()),
            new SchemaStructure(SchemaType.of("object"),
                  new SchemaMembers(new Properties(properties, List.of("name", "price")), Optional.empty())));
      ContractOperation operation = operation(new OperationKey("PATCH /pastry/{name}"),
            new RequestSpec(ParameterSpecs.none(), Optional.of(pastry)), new ResponseSpec("200", Optional.empty()));

      Example example = new NominalExampleDesigner().design(contract(operation),
            ValueResolution.of(new Seed("4211"), ExamplesMode.REQUIRED_ONLY, ValueLanguage.FR, new SeededDrawSource()))
            .examples().stream().findFirst().orElseThrow();

      assertEquals(Optional.of(new ExampleValue("{\"name\":\"Eclair\",\"price\":2.5}")), example.request().body());
      assertEquals(List.of(
            new ValueTrace(ValuePath.requestBody().property("name"), new ExampleValue("\"Eclair\""),
                  ValueOrigin.contract()),
            new ValueTrace(ValuePath.requestBody().property("price"), new ExampleValue("2.5"), ValueOrigin.contract())),
            example.values().values());
   }

   @Test
   void aRequiredOnlyExampleKeepsEachElementOfTheArrayExampleTheContractDeclares() {
      SchemaSpec sizes = new SchemaSpec(
            new DeclaredValues(Optional.of(new ExampleValue("[\"S\",\"L\"]")), EnumeratedValues.none()),
            new SchemaStructure(SchemaType.of("array"),
                  new SchemaMembers(Properties.none(), Optional.of(leaf("string", null)))));
      ContractOperation operation = operation(new OperationKey("PUT /sizes"),
            new RequestSpec(ParameterSpecs.none(), Optional.of(sizes)), new ResponseSpec("200", Optional.empty()));

      Example example = new NominalExampleDesigner().design(contract(operation),
            ValueResolution.of(new Seed("4211"), ExamplesMode.REQUIRED_ONLY, ValueLanguage.FR, new SeededDrawSource()))
            .examples().stream().findFirst().orElseThrow();

      assertEquals(Optional.of(new ExampleValue("[\"S\",\"L\"]")), example.request().body());
   }

   private static Example onlyExample(ContractOperation operation) {
      return new NominalExampleDesigner().design(contract(operation), COMPLETE).examples().stream().findFirst()
            .orElseThrow();
   }

   private static RestContract contract(ContractOperation... operations) {
      return new RestContract(ApiIdentity.of("API Pastry", "2.0"),
            new ContractPaths(new ContractOperations(List.of(operations)), new UnresolvedReferences(List.of())));
   }

   private static ContractOperation operation(OperationKey key, RequestSpec request, ResponseSpec... responses) {
      return new ContractOperation(key, new OperationSpec(request, new ResponseSpecs(List.of(responses))));
   }

   private static DeclaredExamples declared(String example) {
      SequencedMap<String, ExampleValue> examples = new LinkedHashMap<>();
      examples.put("example", new ExampleValue(example));
      examples.put("other", new ExampleValue("{\"name\":\"Tartelette\"}"));
      return new DeclaredExamples(examples);
   }

   private static SchemaSpec leaf(String type, String example, String... enumeration) {
      return new SchemaSpec(
            new DeclaredValues(Optional.ofNullable(example).map(ExampleValue::new),
                  new EnumeratedValues(Stream.of(enumeration).map(ExampleValue::new).toList())),
            new SchemaStructure(SchemaType.of(type), SchemaMembers.none()));
   }

   private static SchemaSpec array(SchemaSpec items) {
      return new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("array"), new SchemaMembers(Properties.none(), Optional.of(items))));
   }
}
