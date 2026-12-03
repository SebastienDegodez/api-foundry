package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * Story #10: the examples of the declared error responses and the negatives of
 * the request body constraints (E1.2, E1.17), and the notice of an operation
 * without error response.
 */
class DeclaredErrorDesignerTest {
   private static final OperationKey READ_PASTRY = new OperationKey("GET /pastry/{name}");
   private static final OperationKey CREATE_ORDER = new OperationKey("POST /orders");
   private static final MediaType JSON = new MediaType("application/json");
   private static final ValueResolution RESOLUTION = ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE,
         ValueLanguage.FR, new SeededDrawSource());
   private static final RequestSpec NO_REQUEST = new RequestSpec(ParameterSpecs.none(), Optional.empty());

   @Test
   void designsOneDeclaredErrorExamplePerErrorResponseInContractOrder() {
      ContractOperation operation = operation(READ_PASTRY, NO_REQUEST, response("200"), response("404"),
            response("default"), response("4XX"), response("500"), response("302"), response("40"), response("4040"));

      List<Example> examples = errors(operation);

      assertEquals(List.of("declared-error-404 404", "declared-error-500 500"),
            examples.stream().map(example -> example.name() + " " + example.response().status()).toList());
      examples.forEach(example -> assertEquals(Technique.DECLARED_ERROR, example.technique()));
      examples.forEach(example -> assertEquals(READ_PASTRY, example.operation()));
   }

   @Test
   void reproducesTheErrorResponseWithItsNominalPayload() {
      ResponseSpec notFound = new ResponseSpec("404", Optional
            .of(new DeclaredContent(JSON, new BodySpec(Optional.empty(), declared("{\"title\":\"Unknown\"}")))));

      Example example = errors(operation(READ_PASTRY, NO_REQUEST, notFound)).getFirst();

      assertEquals(
            new ExampleResponse("404",
                  Optional.of(new Payload(JSON, Optional.of(new ExampleValue("{\"title\":\"Unknown\"}"))))),
            example.response());
   }

   static Stream<Arguments> absentValues() {
      return Stream.of(Arguments.of("string", "\"Millefeuille\"", "\"unknown-name-404\""),
            Arguments.of("string", "\"unknown-name-404\"", "\"unknown-name-404-1\""),
            Arguments.of(null, null, "\"unknown-name-404\""), Arguments.of("integer", "42", "999404"),
            Arguments.of("number", "999404", "9994041"), Arguments.of("boolean", "true", "\"unknown-name-404\""));
   }

   @ParameterizedTest(name = "{0} declaring {1} takes {2}")
   @MethodSource("absentValues")
   void givesThePathParameterAValueTheContractDoesNotDeclare(String type, String declaredExample, String absentValue) {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name", leaf(type, declaredExample));
      parameters.put("lang", leaf("string", "\"fr\""));
      parameters.put("unresolved", leaf("string", null));
      ContractOperation operation = operation(READ_PASTRY,
            new RequestSpec(new ParameterSpecs(parameters), Optional.of(leaf("object", "{\"a\":1}"))), response("404"));

      ExampleRequest request = errors(operation).getFirst().request();

      assertEquals(List.of("name=" + absentValue, "lang=\"fr\""), parameters(request));
      assertEquals(Optional.of(new ExampleValue("{\"a\":1}")), request.body());
   }

   @Test
   void takesAValueDistinctPerErrorStatusAndAvoidsAnEnumeratedValue() {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name",
            new SchemaSpec(
                  new DeclaredValues(Optional.empty(),
                        new EnumeratedValues(List.of(new ExampleValue("\"unknown-name-409\"")))),
                  new SchemaStructure(SchemaType.of("string"), SchemaMembers.none())));
      ContractOperation operation = operation(READ_PASTRY,
            new RequestSpec(new ParameterSpecs(parameters), Optional.empty()), response("404"), response("409"));

      List<String> values = errors(operation).stream().flatMap(example -> parameters(example.request()).stream())
            .toList();

      assertEquals(List.of("name=\"unknown-name-404\"", "name=\"unknown-name-409-1\""), values);
   }

   static Stream<Arguments> validationResponses() {
      return Stream.of(Arguments.of(List.of("422", "400"), "400", List.of("declared-error-422")),
            Arguments.of(List.of("404", "422"), "422", List.of("declared-error-404")));
   }

   @ParameterizedTest(name = "{0} gives the negatives to {1}")
   @MethodSource("validationResponses")
   void givesTheNegativesToTheFirst400ElseTheFirst422(List<String> statuses, String validation,
         List<String> declaredErrors) {
      ContractOperation operation = operation(CREATE_ORDER,
            new RequestSpec(ParameterSpecs.none(), Optional.of(leaf("integer", "3"))),
            statuses.stream().map(DeclaredErrorDesignerTest::response).toArray(ResponseSpec[]::new));

      List<Example> examples = errors(operation);

      assertEquals(Stream.concat(declaredErrors.stream(), Stream.of("negative-type")).sorted().toList(),
            examples.stream().map(Example::name).sorted().toList());
      Example negative = examples.stream().filter(example -> example.name().equals("negative-type")).findFirst()
            .orElseThrow();
      assertEquals(validation, negative.response().status());
      assertEquals(Technique.CONSTRAINT_NEGATIVE, negative.technique());
      assertEquals(Optional.of(new ExampleValue("\"not-an-integer\"")), negative.request().body());
   }

   @Test
   void givesTheValidationResponseADeclaredErrorExampleWhenTheBodyHasNoConstraint() {
      ContractOperation operation = operation(CREATE_ORDER, NO_REQUEST, response("400"));

      assertEquals(List.of("declared-error-400"), errors(operation).stream().map(Example::name).toList());
   }

   @Test
   void designsNoNegativeWithoutAValidationErrorResponse() {
      ContractOperation operation = operation(CREATE_ORDER,
            new RequestSpec(ParameterSpecs.none(), Optional.of(leaf("integer", "3"))), response("201"),
            response("404"));

      assertEquals(List.of("declared-error-404"), errors(operation).stream().map(Example::name).toList());
   }

   @Test
   void designsOneNegativePerConstraintOfTheBodyFieldsInContractOrder() {
      SequencedMap<String, SchemaSpec> customer = new LinkedHashMap<>();
      customer.put("email", schema(new SchemaType("string", "email"), SchemaMembers.none()));
      customer.put("nickname", leaf(null, null));
      SequencedMap<String, SchemaSpec> order = new LinkedHashMap<>();
      order.put("customer", schema(SchemaType.of("object"),
            new SchemaMembers(new Properties(customer, List.of("email", "absent")), Optional.empty())));
      order.put("reference", patterned(SchemaType.of("string"), "^ORD-[0-9]{6}$"));
      order.put("lines", schema(SchemaType.of("array"),
            new SchemaMembers(Properties.none(), Optional.of(schema(SchemaType.of("integer"), SchemaMembers.none())))));
      SchemaSpec body = new SchemaSpec(new DeclaredValues(Optional.of(new ExampleValue(
            "{ \"customer\" : { \"email\" : \"lea@example.com\" , \"tags\" : [\"a,}\", {\"b\":\"]\"}] }, \"reference\":\"ORD-104233\" }")),
            EnumeratedValues.none()),
            new SchemaStructure(SchemaType.of("object"),
                  new SchemaMembers(new Properties(order, List.of("customer")), Optional.empty())));
      ContractOperation operation = operation(CREATE_ORDER, new RequestSpec(ParameterSpecs.none(), Optional.of(body)),
            response("201"), response("400"));

      Map<String, String> negatives = new LinkedHashMap<>();
      errors(operation).forEach(example -> negatives.put(example.name(),
            example.request().body().map(ExampleValue::json).orElse("none") + " " + example.response().status()));

      // A member the negative does not touch keeps its text as the contract wrote it.
      String customerAsWritten = "{ \"email\" : \"lea@example.com\" , \"tags\" : [\"a,}\", {\"b\":\"]\"}] }";
      String tags = "\"tags\":[\"a,}\", {\"b\":\"]\"}]";
      Map<String, String> expected = new LinkedHashMap<>();
      expected.put("negative-type", "\"not-an-object\" 400");
      expected.put("negative-type-customer", "{\"customer\":\"not-an-object\",\"reference\":\"ORD-104233\"} 400");
      expected.put("negative-required-customer", "{\"reference\":\"ORD-104233\"} 400");
      expected.put("negative-type-customer.email",
            "{\"customer\":{\"email\":12345," + tags + "},\"reference\":\"ORD-104233\"} 400");
      expected.put("negative-format-customer.email",
            "{\"customer\":{\"email\":\"claire.martin\"," + tags + "},\"reference\":\"ORD-104233\"} 400");
      expected.put("negative-required-customer.email",
            "{\"customer\":{" + tags + "},\"reference\":\"ORD-104233\"} 400");
      expected.put("negative-type-reference", "{\"customer\":" + customerAsWritten + ",\"reference\":12345} 400");
      expected.put("negative-pattern-reference", "{\"customer\":" + customerAsWritten + ",\"reference\":\"!\"} 400");
      expected.put("negative-type-lines",
            "{\"customer\":" + customerAsWritten + ",\"reference\":\"ORD-104233\",\"lines\":\"not-an-array\"} 400");
      assertEquals(expected, negatives);
   }

   @Test
   void createsTheObjectsOnTheWayWhenTheNominalBodyLacksThem() {
      SequencedMap<String, SchemaSpec> customer = new LinkedHashMap<>();
      customer.put("email", schema(new SchemaType(null, "email"), SchemaMembers.none()));
      SequencedMap<String, SchemaSpec> order = new LinkedHashMap<>();
      order.put("customer", schema(null, new SchemaMembers(new Properties(customer, List.of()), Optional.empty())));
      SchemaSpec body = schema(null, new SchemaMembers(new Properties(order, List.of()), Optional.empty()));
      ContractOperation operation = operation(CREATE_ORDER, new RequestSpec(ParameterSpecs.none(), Optional.of(body)),
            response("422"));

      assertEquals(List.of(Optional.of(new ExampleValue("{\"customer\":{\"email\":\"claire.martin\"}}"))),
            errors(operation).stream().map(example -> example.request().body()).toList());
   }

   @Test
   void replacesAValueOnTheWayThatIsNotAnObject() {
      SequencedMap<String, SchemaSpec> customer = new LinkedHashMap<>();
      customer.put("email", schema(new SchemaType(null, "email"), SchemaMembers.none()));
      SequencedMap<String, SchemaSpec> order = new LinkedHashMap<>();
      order.put("customer", schema(null, new SchemaMembers(new Properties(customer, List.of()), Optional.empty())));
      SchemaSpec body = new SchemaSpec(
            new DeclaredValues(Optional.of(new ExampleValue("{\"customer\":\"C-1\",\"note\":true}")),
                  EnumeratedValues.none()),
            new SchemaStructure(new SchemaType(null, null),
                  new SchemaMembers(new Properties(order, List.of()), Optional.empty())));
      ContractOperation operation = operation(CREATE_ORDER, new RequestSpec(ParameterSpecs.none(), Optional.of(body)),
            response("400"));

      assertEquals(Optional.of(new ExampleValue("{\"customer\":{\"email\":\"claire.martin\"},\"note\":true}")),
            errors(operation).getFirst().request().body());
   }

   @Test
   void escapesTheFieldNamesItWrites() {
      SequencedMap<String, SchemaSpec> order = new LinkedHashMap<>();
      order.put("we\"ird\\", schema(SchemaType.of("boolean"), SchemaMembers.none()));
      SchemaSpec body = new SchemaSpec(
            new DeclaredValues(Optional.of(new ExampleValue("{\"we\\\"ird\\\\\":true}")), EnumeratedValues.none()),
            new SchemaStructure(new SchemaType(null, null),
                  new SchemaMembers(new Properties(order, List.of()), Optional.empty())));
      ContractOperation operation = operation(CREATE_ORDER, new RequestSpec(ParameterSpecs.none(), Optional.of(body)),
            response("400"));

      Example negative = errors(operation).getFirst();

      assertEquals("negative-type-we\"ird\\", negative.name());
      assertEquals(Optional.of(new ExampleValue("{\"we\\\"ird\\\\\":\"not-a-boolean\"}")), negative.request().body());
   }

   static Stream<Arguments> constraints() {
      return Stream.of(Arguments.of(schema(new SchemaType("string", null), SchemaMembers.none()), List.of("12345")),
            Arguments.of(schema(new SchemaType("integer", "int32"), SchemaMembers.none()),
                  List.of("\"not-an-integer\"")),
            Arguments.of(schema(new SchemaType("number", "double"), SchemaMembers.none()), List.of("\"not-a-number\"")),
            Arguments.of(schema(new SchemaType("unknown", null), SchemaMembers.none()), List.of()),
            Arguments.of(schema(new SchemaType(null, "date"), SchemaMembers.none()), List.of("\"not-a-date\"")),
            Arguments.of(schema(new SchemaType(null, "date-time"), SchemaMembers.none()),
                  List.of("\"not-a-date-time\"")),
            Arguments.of(schema(new SchemaType(null, "uuid"), SchemaMembers.none()), List.of("\"not-a-uuid\"")),
            Arguments.of(schema(new SchemaType(null, "uri"), SchemaMembers.none()), List.of("\"not a uri\"")),
            Arguments.of(schema(new SchemaType(null, "ipv4"), SchemaMembers.none()), List.of("\"256.0.0.1\"")),
            Arguments.of(schema(new SchemaType(null, "ipv6"), SchemaMembers.none()), List.of("\"not-an-ipv6\"")),
            Arguments.of(schema(new SchemaType(null, "password"), SchemaMembers.none()), List.of()),
            Arguments.of(patterned(new SchemaType(null, null), "^[A-Z]+$"), List.of("\"!\"")),
            Arguments.of(patterned(new SchemaType(null, null), "!"), List.of("\"0\"")),
            Arguments.of(patterned(new SchemaType(null, null), "[!0]"), List.of("\"a\"")),
            Arguments.of(patterned(new SchemaType(null, null), "[!0a]"), List.of("\"\"")),
            Arguments.of(patterned(new SchemaType(null, null), ".*"), List.of()),
            Arguments.of(patterned(new SchemaType(null, null), "[unclosed"), List.of()));
   }

   @ParameterizedTest(name = "[{index}] is violated by {1}")
   @MethodSource("constraints")
   void violatesEachConstraintWithAValueOfItsOwn(SchemaSpec field, List<String> violatingValues) {
      ContractOperation operation = operation(CREATE_ORDER, new RequestSpec(ParameterSpecs.none(), Optional.of(field)),
            response("400"));

      List<String> values = errors(operation).stream()
            .filter(example -> example.technique() == Technique.CONSTRAINT_NEGATIVE)
            .map(example -> example.request().body().orElseThrow().json()).toList();

      assertEquals(violatingValues, values);
   }

   @Test
   void tracesTheValuesOfAnErrorExampleButTheFieldItViolates() {
      SequencedMap<String, SchemaSpec> customer = new LinkedHashMap<>();
      customer.put("email", schema(new SchemaType("string", "email"), SchemaMembers.none()));
      SequencedMap<String, SchemaSpec> order = new LinkedHashMap<>();
      order.put("customer",
            schema(SchemaType.of("object"), new SchemaMembers(new Properties(customer, List.of()), Optional.empty())));
      order.put("customerEmail", schema(new SchemaType("string", "email"), SchemaMembers.none()));
      order.put("lines", schema(SchemaType.of("array"), new SchemaMembers(Properties.none(),
            Optional.of(schema(new SchemaType("string", "uuid"), SchemaMembers.none())))));
      SchemaSpec body = schema(SchemaType.of("object"), new SchemaMembers(new Properties(order), Optional.empty()));
      ContractOperation operation = operation(CREATE_ORDER, new RequestSpec(ParameterSpecs.none(), Optional.of(body)),
            response("201"), response("400"));

      Map<String, List<String>> traced = new LinkedHashMap<>();
      errors(operation).forEach(example -> traced.put(example.name(),
            example.values().values().stream().map(trace -> trace.path().text()).toList()));

      assertEquals(List.of("request.body.customerEmail", "request.body.lines[0]"),
            traced.get("negative-type-customer"));
      assertEquals(List.of("request.body.customerEmail", "request.body.lines[0]"),
            traced.get("negative-format-customer.email"));
      assertEquals(List.of("request.body.customer.email", "request.body.lines[0]"),
            traced.get("negative-format-customerEmail"));
      assertEquals(List.of("request.body.customer.email", "request.body.customerEmail"),
            traced.get("negative-type-lines"));
      assertEquals(List.of(), traced.get("negative-type"));
   }

   @Test
   void reportsTheOperationsThatDeclareNoErrorResponse() {
      OperationKey deletePayment = new OperationKey("DELETE /payments/{paymentId}");
      RestContract contract = contract(operation(READ_PASTRY, NO_REQUEST, response("200"), response("500")),
            operation(deletePayment, NO_REQUEST, response("204"), response("default")));

      ExampleDesign design = ExampleDesigner.standard().design(contract, RESOLUTION);

      assertEquals(List.of(new DesignNotice(deletePayment, DesignNoticeReason.NO_DECLARED_ERROR_RESPONSE)),
            design.notices());
      assertEquals("NoDeclaredErrorResponse", DesignNoticeReason.NO_DECLARED_ERROR_RESPONSE.text());
      assertEquals(
            List.of("GET /pastry/{name} nominal nominal", "GET /pastry/{name} declared-error-500 declared-error",
                  "DELETE /payments/{paymentId} nominal nominal"),
            design.examples().stream()
                  .map(example -> example.operation().value() + " " + example.name() + " " + example.technique().text())
                  .toList());
   }

   @Test
   void refusesTwoExamplesWithTheSameKey() {
      Example example = new Example(new ExampleKey(READ_PASTRY, new ExampleName("nominal")),
            ExampleLabel.of(Technique.NOMINAL),
            new ExampleExchange(new ExampleRequest(new ExampleParameters(new LinkedHashMap<>()), Optional.empty()),
                  new ExampleResponse("200", Optional.empty())));

      assertThrows(IllegalArgumentException.class, () -> new ExampleSet(List.of(example, example)));
   }

   @Test
   void namesTheTechniquesAndConstraintsAsTheReviewShowsThem() {
      assertEquals(List.of("nominal", "declared-error", "constraint-negative", "boundary-values",
            "equivalence-partitions", "gherkin", "traffic"),
            Stream.of(Technique.values()).map(Technique::text).toList());
      assertEquals(List.of("type", "format", "pattern", "required"),
            Stream.of(Constraint.values()).map(Constraint::text).toList());
      assertEquals("customer.email", new FieldPath(List.of("customer", "email")).text());
   }

   private static List<Example> errors(ContractOperation operation) {
      return new DeclaredErrorDesigner().design(operation, RESOLUTION).examples().stream().toList();
   }

   private static List<String> parameters(ExampleRequest request) {
      List<String> values = new ArrayList<>();
      request.parameters().forEach((name, value) -> values.add(name + "=" + value.json()));
      return values;
   }

   private static RestContract contract(ContractOperation... operations) {
      return new RestContract(ApiIdentity.of("API Pastry", "2.0"),
            new ContractPaths(new ContractOperations(List.of(operations)), new UnresolvedReferences(List.of())));
   }

   private static ContractOperation operation(OperationKey key, RequestSpec request, ResponseSpec... responses) {
      return new ContractOperation(key, new OperationSpec(request, new ResponseSpecs(List.of(responses))));
   }

   private static ResponseSpec response(String status) {
      return new ResponseSpec(status, Optional.empty());
   }

   private static DeclaredExamples declared(String example) {
      SequencedMap<String, ExampleValue> examples = new LinkedHashMap<>();
      examples.put("example", new ExampleValue(example));
      return new DeclaredExamples(examples);
   }

   private static SchemaSpec leaf(String type, String example) {
      return new SchemaSpec(
            new DeclaredValues(Optional.ofNullable(example).map(ExampleValue::new), EnumeratedValues.none()),
            new SchemaStructure(new SchemaType(type, null), SchemaMembers.none()));
   }

   private static SchemaSpec patterned(SchemaType type, String pattern) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(type, SchemaMembers.none()),
            SchemaConstraints.pattern(pattern));
   }

   private static SchemaSpec schema(SchemaType type, SchemaMembers members) {
      return new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(type == null ? new SchemaType(null, null) : type, members));
   }
}
