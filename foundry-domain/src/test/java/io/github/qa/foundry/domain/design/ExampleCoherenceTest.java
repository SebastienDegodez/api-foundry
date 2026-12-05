package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.Schemas.bounded;
import static io.github.qa.foundry.domain.design.Schemas.inclusive;
import static io.github.qa.foundry.domain.design.Schemas.object;
import static io.github.qa.foundry.domain.design.Schemas.scalar;
import static io.github.qa.foundry.domain.design.Schemas.withExample;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import org.junit.jupiter.api.Test;

/**
 * The examples of one operation hold together (E1.2, E1.8, PRD §5): a response
 * field reuses the value its request gave the field of the same name, and each
 * example of an operation takes its own path parameters, the key Microcks
 * dispatches on, even where no source of PRD §9 gives one. Each value is
 * written {@code path=json origin}.
 */
class ExampleCoherenceTest {
   private static final Seed SEED = new Seed("4211");
   private static final MediaType JSON = new MediaType("application/json");
   private static final OperationKey READ = new OperationKey("GET /pastry/{name}");
   private static final OperationKey CHANGE = new OperationKey("PATCH /pastry/{name}");
   private static final SchemaSpec MILLEFEUILLE = withExample("string", null, "\"Millefeuille\"");
   private static final SchemaSpec PASTRY = object("name", scalar("string"), "price",
         bounded("number", inclusive("0.01"), inclusive("999.99")));

   @Test
   void aResponseFieldReusesThePathParameterOfTheSameName() {
      ContractOperation read = operation(READ, new RequestSpec(name(MILLEFEUILLE), Optional.empty()));

      Example nominal = onlyExample(new NominalExampleDesigner(), read, resolution(List.of("Eclair")));

      assertEquals(List.of("request.parameters.name=\"Millefeuille\" contract",
            "response.body.name=\"Millefeuille\" contract", "response.body.price=4.4 contract"), traces(nominal));
   }

   @Test
   void aResponseFieldReusesTheBodyFieldOfTheSameNameBeforeTheParameter() {
      ContractOperation change = operation(CHANGE,
            new RequestSpec(name(MILLEFEUILLE), Optional.of(object("name", scalar("string")))));

      Example nominal = onlyExample(new NominalExampleDesigner(), change, resolution(List.of("Eclair")));

      assertEquals(
            List.of("request.parameters.name=\"Millefeuille\" contract",
                  "request.body.name=\"Eclair\" dictionary pastry-names.csv",
                  "response.body.name=\"Eclair\" dictionary pastry-names.csv", "response.body.price=4.4 contract"),
            traces(nominal));
   }

   @Test
   void aResponseFieldReusesTheValueATechniqueSets() {
      ContractOperation change = operation(CHANGE, new RequestSpec(name(MILLEFEUILLE), Optional.of(PASTRY)));
      ExampleTechnique boundaries = new ConstraintExampleDesigner(ExampleLabel.of(Technique.BOUNDARY_VALUES),
            new BoundaryValuesV1());

      List<Example> examples = boundaries.design(change, resolution(List.of("Eclair"))).examples().stream().toList();

      assertEquals("response.body.price=0.01 technique boundary.values v1", traces(examples.getFirst()).getLast());
   }

   @Test
   void eachExampleOfAnOperationTakesItsOwnPathParameterFromTheDictionaryThenNumbered() {
      ContractOperation change = operation(CHANGE, new RequestSpec(name(MILLEFEUILLE), Optional.of(PASTRY)));
      ExampleDesigner designer = new ExampleDesigner(List.of(new NominalExampleDesigner(),
            new ConstraintExampleDesigner(ExampleLabel.of(Technique.BOUNDARY_VALUES), new BoundaryValuesV1())));
      ValueResolution resolution = resolution(List.of("Millefeuille", "Eclair"));

      List<String> names = pathNames(designer.design(contract(change), resolution));

      assertEquals(List.of("\"Millefeuille\" contract", "\"Eclair\" dictionary pastry-names.csv",
            "\"Millefeuille-2\" dispatch key"), names);
      assertEquals(names, pathNames(designer.design(contract(change), resolution)));
   }

   @Test
   void anEnumeratedPathParameterTakesTheNextValueTheContractEnumeratesThenSharesItsKey() {
      SchemaSpec kinds = new SchemaSpec(
            new DeclaredValues(Optional.empty(),
                  new EnumeratedValues(List.of(new ExampleValue("\"A\""), new ExampleValue("\"B\"")))),
            new SchemaStructure(new SchemaType("string", null), SchemaMembers.none()));
      ContractOperation change = operation(CHANGE, new RequestSpec(name(kinds), Optional.of(PASTRY)));
      ExampleDesigner designer = new ExampleDesigner(List.of(new NominalExampleDesigner(),
            new ConstraintExampleDesigner(ExampleLabel.of(Technique.BOUNDARY_VALUES), new BoundaryValuesV1())));

      List<String> names = pathNames(designer.design(contract(change), resolution(List.of())));

      assertEquals(List.of("\"A\" contract", "\"B\" contract", "\"A\" contract"), names);
   }

   @Test
   void eachOperationKeepsItsOwnPathParameters() {
      ContractOperation read = operation(READ, new RequestSpec(name(MILLEFEUILLE), Optional.empty()));
      ContractOperation change = operation(CHANGE, new RequestSpec(name(MILLEFEUILLE), Optional.empty()));

      List<String> names = pathNames(ExampleDesigner.standard().design(contract(read, change), resolution(List.of())));

      assertEquals(List.of("\"Millefeuille\" contract", "\"Millefeuille\" contract"), names);
   }

   @Test
   void aRequiredPathParameterNoSourceGivesIsNamedAfterItself() {
      ContractOperation read = operation(READ, new RequestSpec(name(scalar("string")), Optional.empty()));

      List<String> names = pathNames(
            new ExampleDesigner(List.of(new NominalExampleDesigner())).design(contract(read), resolution(List.of())));

      assertEquals(List.of("\"name-1\" dispatch key"), names);
   }

   @Test
   void aNumberedPathParameterCountsFromOne() {
      OperationKey order = new OperationKey("GET /orders/{id}");
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("id", withExample("integer", null, "2"));
      ContractOperation read = new ContractOperation(order,
            new OperationSpec(
                  new RequestSpec(new ParameterSpecs(parameters),
                        Optional.of(object("quantity", bounded("integer", inclusive("1"), inclusive("2"))))),
                  new ResponseSpecs(List.of(new ResponseSpec("200", Optional.empty())))));
      ExampleDesigner designer = new ExampleDesigner(List.of(new NominalExampleDesigner(),
            new ConstraintExampleDesigner(ExampleLabel.of(Technique.BOUNDARY_VALUES), new BoundaryValuesV1())));

      List<String> ids = designer.design(contract(read), resolution(List.of())).examples().stream()
            .map(example -> parameter(example, "id")).toList();

      assertEquals(List.of("2", "1", "3"), ids);
   }

   @Test
   void aBooleanPathParameterKeepsItsOnlyValue() {
      OperationKey flag = new OperationKey("PUT /flags/{on}");
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("on", withExample("boolean", null, "true"));
      ContractOperation put = new ContractOperation(flag,
            new OperationSpec(
                  new RequestSpec(new ParameterSpecs(parameters),
                        Optional.of(object("quantity", bounded("integer", inclusive("1"), inclusive("2"))))),
                  new ResponseSpecs(List.of(new ResponseSpec("200", Optional.empty())))));
      ExampleDesigner designer = new ExampleDesigner(List.of(new NominalExampleDesigner(),
            new ConstraintExampleDesigner(ExampleLabel.of(Technique.BOUNDARY_VALUES), new BoundaryValuesV1())));

      List<String> values = designer.design(contract(put), resolution(List.of())).examples().stream()
            .map(example -> parameter(example, "on")).toList();

      assertEquals(List.of("true", "true", "true"), values);
   }

   @Test
   void theValuesATechniqueSetsOnAPathParameterAreTakenBeforeTheOtherExamplesNumberTheirs() {
      List<String> ids = orderIds(identifier("1", "10"));

      assertEquals(List.of("2", "1", "0", "10", "11", "3", "4", "5", "6"), ids);
   }

   @Test
   void aPathParameterWithoutAcceptedValueLeftKeepsItsResolvedValue() {
      List<String> ids = orderIds(identifier("1", "2"));

      assertEquals(List.of("2", "1", "0", "2", "3", "2", "2", "2", "2"), ids);
   }

   @Test
   void aResponseFieldReusesTheRequestValueOnlyWhenItsSchemaAcceptsIt() {
      OperationKey item = new OperationKey("GET /items/{id}");
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("id", withExample("string", null, "\"abc\""));
      SchemaSpec response = object("id", withExample("integer", null, "7"));
      ContractOperation read = new ContractOperation(item, new OperationSpec(
            new RequestSpec(new ParameterSpecs(parameters), Optional.empty()),
            new ResponseSpecs(List.of(new ResponseSpec("200", Optional
                  .of(new DeclaredContent(JSON, new BodySpec(Optional.of(response), DeclaredExamples.none()))))))));

      Example nominal = onlyExample(new NominalExampleDesigner(), read, resolution(List.of()));

      assertEquals(List.of("request.parameters.id=\"abc\" contract", "response.body.id=7 contract"), traces(nominal));
   }

   @Test
   void aNumberedPathParameterTheSchemaRejectsIsNotTaken() {
      SchemaSpec uuid = withExample("string", "uuid", "\"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23\"");
      SchemaSpec onlyA = new SchemaSpec(
            new DeclaredValues(Optional.empty(), new EnumeratedValues(List.of(new ExampleValue("\"A\"")))),
            new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()));

      assertEquals(List.of("\"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23\"", "\"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23\"",
            "\"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23\""), keysOf(uuid));
      assertEquals(List.of("\"A\"", "\"A\"", "\"A\""), keysOf(onlyA));
   }

   /**
    * The key of each example of {@code PATCH /orders/{key}}: nominal, then two
    * valid quantities.
    */
   private static List<String> keysOf(SchemaSpec key) {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("key", key);
      ContractOperation change = new ContractOperation(new OperationKey("PATCH /orders/{key}"),
            new OperationSpec(
                  new RequestSpec(new ParameterSpecs(parameters),
                        Optional.of(object("quantity", bounded("integer", inclusive("1"), inclusive("2"))))),
                  new ResponseSpecs(List.of(new ResponseSpec("200", Optional.empty())))));
      return designWithBoundaries(change).examples().stream().map(example -> parameter(example, "key")).toList();
   }

   /** An integer identifier between the bounds, declaring the example 2. */
   private static SchemaSpec identifier(String minimum, String maximum) {
      return new SchemaSpec(new DeclaredValues(Optional.of(new ExampleValue("2")), EnumeratedValues.none()),
            new SchemaStructure(SchemaType.of("integer"), SchemaMembers.none()),
            new SchemaConstraints(new NumericRange(Optional.of(inclusive(minimum)), Optional.of(inclusive(maximum))),
                  LengthRange.none(), Optional.empty()));
   }

   /**
    * The id of each example of {@code PATCH /orders/{id}}, nominal then boundary
    * values, the quantity between 5 and 6, responses 200 and 400.
    */
   private static List<String> orderIds(SchemaSpec id) {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("id", id);
      ContractOperation change = new ContractOperation(new OperationKey("PATCH /orders/{id}"), new OperationSpec(
            new RequestSpec(new ParameterSpecs(parameters),
                  Optional.of(object("quantity", bounded("integer", inclusive("5"), inclusive("6"))))),
            new ResponseSpecs(
                  List.of(new ResponseSpec("200", Optional.empty()), new ResponseSpec("400", Optional.empty())))));
      return designWithBoundaries(change).examples().stream().map(example -> parameter(example, "id")).toList();
   }

   private static ExampleDesign designWithBoundaries(ContractOperation operation) {
      return new ExampleDesigner(List.of(new NominalExampleDesigner(),
            new ConstraintExampleDesigner(ExampleLabel.of(Technique.BOUNDARY_VALUES), new BoundaryValuesV1())))
            .design(contract(operation), resolution(List.of()));
   }

   private static ValueResolution resolution(List<String> pastryNames) {
      return ValueResolution.of(SEED, ExamplesMode.COMPLETE, ValueLanguage.FR, new SeededDrawSource())
            .with(new TeamDictionaries(SEED, List.of(new ValueDictionary("pastry-names.csv", "name", pastryNames)),
                  new SeededDrawSource()));
   }

   private static ParameterSpecs name(SchemaSpec schema) {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name", schema);
      return new ParameterSpecs(parameters);
   }

   private static ContractOperation operation(OperationKey key, RequestSpec request) {
      SchemaSpec response = object("name", scalar("string"), "price", withExample("number", null, "4.4"));
      return new ContractOperation(key, new OperationSpec(request, new ResponseSpecs(List.of(new ResponseSpec("200",
            Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(response), DeclaredExamples.none()))))))));
   }

   private static RestContract contract(ContractOperation... operations) {
      return new RestContract(ApiIdentity.of("API Pastry", "2.0"),
            new ContractPaths(new ContractOperations(List.of(operations)), new UnresolvedReferences(List.of())));
   }

   private static Example onlyExample(ExampleTechnique technique, ContractOperation operation,
         ValueResolution resolution) {
      List<Example> examples = technique.design(contract(operation), resolution).examples().stream().toList();
      assertEquals(1, examples.size());
      return examples.getFirst();
   }

   private static List<String> traces(Example example) {
      return example.values().values().stream()
            .map(trace -> trace.path().text() + "=" + trace.value().json() + " " + trace.origin().source()).toList();
   }

   private static String parameter(Example example, String name) {
      SequencedMap<String, String> values = new LinkedHashMap<>();
      example.request().parameters().forEach((parameter, value) -> values.put(parameter, value.json()));
      return values.get(name);
   }

   private static List<String> pathNames(ExampleDesign design) {
      return design.examples().stream()
            .flatMap(example -> example.values().values().stream()
                  .filter(trace -> trace.path().text().equals("request.parameters.name"))
                  .map(trace -> trace.value().json() + " " + trace.origin().source()))
            .toList();
   }
}
