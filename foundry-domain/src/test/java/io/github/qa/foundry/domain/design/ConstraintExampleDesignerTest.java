package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.Schemas.array;
import static io.github.qa.foundry.domain.design.Schemas.bounded;
import static io.github.qa.foundry.domain.design.Schemas.inclusive;
import static io.github.qa.foundry.domain.design.Schemas.object;
import static io.github.qa.foundry.domain.design.Schemas.withExample;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import org.junit.jupiter.api.Test;

/**
 * The designer of a catalogue technique on request shapes and responses no
 * scenario of story #12 declares: parameters, nested properties, arrays, a
 * missing validation error response, the 422 fallback. Each example is written
 * {@code name | parameters | body | status}.
 */
class ConstraintExampleDesignerTest {
   private static final ValueResolution RESOLUTION = ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE,
         ValueLanguage.FR, new SeededDrawSource());
   private static final OperationKey LIST = new OperationKey("GET /pastry");
   private static final OperationKey ORDER = new OperationKey("POST /orders");
   private static final ExampleLabel BOUNDARIES = ExampleLabel.of(Technique.BOUNDARY_VALUES);
   private static final SchemaSpec LIMIT = bounded("integer", inclusive("1"), inclusive("2"));
   private static final SchemaSpec NAME = withExample("string", null, "\"Lea\"");

   private final ConstraintExampleDesigner designer = new ConstraintExampleDesigner(BOUNDARIES, new BoundaryValuesV1());

   @Test
   void setsOneParameterAtATimeTheOthersNominal() {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name", NAME);
      parameters.put("limit", LIMIT);
      parameters.put("tags", array(NAME));
      RequestSpec request = new RequestSpec(new ParameterSpecs(parameters), Optional.empty());

      ExampleDesign design = designer.design(contract(new ContractOperation(LIST, spec(request, "200", "400"))),
            RESOLUTION);

      assertEquals(List.of("boundary.values limit 1 | name=\"Lea\" limit=1 tags=[\"Lea\"] | - | 200",
            "boundary.values limit 0 | name=\"Lea\" limit=0 tags=[\"Lea\"] | - | 400",
            "boundary.values limit 2 | name=\"Lea\" limit=2 tags=[\"Lea\"] | - | 200",
            "boundary.values limit 3 | name=\"Lea\" limit=3 tags=[\"Lea\"] | - | 400"), lines(design));
      assertEquals(List.of("GET /pastry name BOUNDARY_VALUES no-constraint"), gaps(design));
   }

   @Test
   void tracesTheFieldItSetsToItsTechniqueInPlaceOfItsNominalValue() {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("limit", LIMIT);
      parameters.put("name", NAME);
      RequestSpec request = new RequestSpec(new ParameterSpecs(parameters),
            Optional.of(object("quantity", LIMIT, "label", NAME)));

      ExampleDesign design = designer.design(contract(new ContractOperation(ORDER, spec(request, "201", "400"))),
            RESOLUTION);

      Map<String, List<String>> traced = new LinkedHashMap<>();
      design.examples().stream().forEach(example -> traced.put(example.name(), example.values().values().stream()
            .map(trace -> trace.path().text() + "=" + trace.value().json() + " " + trace.origin().source()).toList()));
      assertEquals(List.of("request.parameters.limit=1 technique boundary.values v1",
            "request.parameters.name=\"Lea\" contract", "request.body.quantity=1 generators.format v1",
            "request.body.label=\"Lea\" contract"), traced.get("boundary.values limit 1"));
      assertEquals(
            List.of("request.parameters.limit=1 generators.format v1", "request.parameters.name=\"Lea\" contract",
                  "request.body.quantity=3 technique boundary.values v1", "request.body.label=\"Lea\" contract"),
            traced.get("boundary.values quantity 3"));
   }

   @Test
   void reportsAFieldNamedLikeAParameterOnceWhenNeitherIsCovered() {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name", NAME);
      RequestSpec request = new RequestSpec(new ParameterSpecs(parameters), Optional.of(object("name", NAME)));

      ExampleDesign design = designer.design(contract(new ContractOperation(ORDER, spec(request, "201", "400"))),
            RESOLUTION);

      assertEquals(List.of("POST /orders name BOUNDARY_VALUES no-constraint"), gaps(design));
   }

   @Test
   void setsANestedPropertyInsideTheNominalBody() {
      SchemaSpec body = object("customer", object("age", bounded("integer", inclusive("18"), null), "name", NAME),
            "lines", array(NAME), "note", object());
      RequestSpec request = new RequestSpec(ParameterSpecs.none(), Optional.of(body));

      ExampleDesign design = designer.design(contract(new ContractOperation(ORDER, spec(request, "201", "400"))),
            RESOLUTION);

      assertEquals(List.of(
            "boundary.values customer.age 18 | - | {\"customer\":{\"age\":18,\"name\":\"Lea\"},\"lines\":[\"Lea\"],\"note\":{}} | 201",
            "boundary.values customer.age 17 | - | {\"customer\":{\"age\":17,\"name\":\"Lea\"},\"lines\":[\"Lea\"],\"note\":{}} | 400"),
            lines(design));
      assertEquals(List.of("POST /orders customer.name BOUNDARY_VALUES no-constraint"), gaps(design));
   }

   @Test
   void inventsNoErrorResponseAndReportsNothingForAFieldItsValidValuesCover() {
      RequestSpec request = new RequestSpec(ParameterSpecs.none(), Optional.of(object("limit", LIMIT)));

      ExampleDesign design = designer.design(contract(new ContractOperation(ORDER, spec(request, "201", "404"))),
            RESOLUTION);

      assertEquals(List.of("boundary.values limit 1 | - | {\"limit\":1} | 201",
            "boundary.values limit 2 | - | {\"limit\":2} | 201"), lines(design));
      assertEquals(List.of(), gaps(design));
   }

   @Test
   void reportsTheFieldWithoutErrorResponseWhenNoneOfItsValuesGivesAnExample() {
      RequestSpec request = new RequestSpec(ParameterSpecs.none(), Optional.of(object("limit", LIMIT)));

      ExampleDesign design = designer.design(contract(new ContractOperation(ORDER, spec(request, "404"))), RESOLUTION);

      assertEquals(List.of(), lines(design));
      assertEquals(List.of("POST /orders limit BOUNDARY_VALUES no-error-response"), gaps(design));
   }

   @Test
   void reportsNothingWhenEveryValueIsValidWithoutErrorResponse() {
      ConstraintExampleDesigner partitions = new ConstraintExampleDesigner(
            ExampleLabel.of(Technique.EQUIVALENCE_PARTITIONS), new EquivalencePartitionsV1());
      RequestSpec request = new RequestSpec(ParameterSpecs.none(),
            Optional.of(object("gift", Schemas.enumerated("boolean", "true", "false"))));

      ExampleDesign design = partitions.design(contract(new ContractOperation(ORDER, spec(request, "201"))),
            RESOLUTION);

      assertEquals(List.of("equivalence.partitions gift false | - | {\"gift\":false} | 201"), lines(design));
      assertEquals(List.of(), gaps(design));
   }

   @Test
   void takesTheDeclared422WhenNo400IsDeclared() {
      RequestSpec request = new RequestSpec(ParameterSpecs.none(), Optional.of(object("limit", LIMIT)));

      ExampleDesign design = designer.design(contract(new ContractOperation(ORDER, spec(request, "422", "404", "201"))),
            RESOLUTION);

      assertEquals(List.of("boundary.values limit 1 | - | {\"limit\":1} | 201",
            "boundary.values limit 0 | - | {\"limit\":0} | 422", "boundary.values limit 2 | - | {\"limit\":2} | 201",
            "boundary.values limit 3 | - | {\"limit\":3} | 422"), lines(design));
      assertEquals(List.of(), gaps(design));
   }

   @Test
   void prefersTheDeclared400ToThe422() {
      RequestSpec request = new RequestSpec(ParameterSpecs.none(), Optional.of(object("limit", LIMIT)));

      ExampleDesign design = designer.design(contract(new ContractOperation(ORDER, spec(request, "422", "400"))),
            RESOLUTION);

      assertEquals(List.of("boundary.values limit 0 | - | {\"limit\":0} | 400",
            "boundary.values limit 3 | - | {\"limit\":3} | 400"), lines(design));
   }

   @Test
   void labelsEachExampleWithItsTechniqueAndAlgorithmInContractOrder() {
      RequestSpec request = new RequestSpec(ParameterSpecs.none(), Optional.of(object("limit", LIMIT)));
      RequestSpec noField = new RequestSpec(ParameterSpecs.none(), Optional.of(Schemas.scalar("string")));

      ExampleDesign design = designer.design(contract(new ContractOperation(LIST, spec(noField, "200", "400")),
            new ContractOperation(ORDER, spec(request, "200", "400"))), RESOLUTION);

      assertEquals(List.of(BOUNDARIES), design.examples().stream().map(Example::label).distinct().toList());
      assertEquals(List.of(ORDER), design.examples().stream().map(Example::operation).distinct().toList());
      assertEquals(List.of(), gaps(design));
   }

   private static OperationSpec spec(RequestSpec request, String... statuses) {
      return new OperationSpec(request, new ResponseSpecs(
            Arrays.stream(statuses).map(status -> new ResponseSpec(status, Optional.empty())).toList()));
   }

   private static RestContract contract(ContractOperation... operations) {
      return new RestContract(ApiIdentity.of("Shop API", "1.0"),
            new ContractPaths(new ContractOperations(List.of(operations)), new UnresolvedReferences(List.of())));
   }

   private static List<String> lines(ExampleDesign design) {
      return design.examples().stream()
            .map(example -> example.name() + " | " + parameters(example) + " | "
                  + example.request().body().map(ExampleValue::json).orElse("-") + " | " + example.response().status())
            .toList();
   }

   private static String parameters(Example example) {
      if (example.request().parameters().isEmpty()) {
         return "-";
      }
      StringBuilder parameters = new StringBuilder();
      example.request().parameters()
            .forEach((name, value) -> parameters.append(' ').append(name).append('=').append(value.json()));
      return parameters.toString().strip();
   }

   private static List<String> gaps(ExampleDesign design) {
      return design.gaps().stream().map(gap -> gap.operation().value() + " " + gap.field() + " "
            + gap.label().technique() + " " + gap.reason().text()).toList();
   }
}
