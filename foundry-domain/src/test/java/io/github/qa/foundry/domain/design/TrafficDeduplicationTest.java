package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.math.BigDecimal;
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
 * Which observed calls {@code traffic.dedup v1} puts in one class (E2.16): the
 * partitions of each kind of field, swept two calls at a time, and the bounds
 * that keep untrusted traffic cheap. The acceptance scenarios decide the rule
 * on pastry sizes, statuses and one value outside the contract; this sweep
 * covers the combinations they do not name one by one.
 */
class TrafficDeduplicationTest {
   private static final MediaType JSON = new MediaType("application/json");
   private static final MediaType TEXT = new MediaType("text/plain");
   private static final String LONG_NUMBER = "1" + "0".repeat(70);
   private static final RestContract PASTRY = pastryContract();

   static Stream<Arguments> pairs() {
      return Stream.of(
            Arguments.of("a free name: one class", read("/pastry/Millefeuille", "", "200", body("L", "4.5")),
                  read("/pastry/Eclair", "", "200", body("L", "3.2")), 1, ""),
            Arguments.of("two enumerated sizes: two classes", read("/pastry/Chou", "", "200", body("S", "2.1")),
                  read("/pastry/Chou", "", "200", body("M", "2.1")), 2, ""),
            Arguments.of("two sizes outside the enumeration: one class, noted",
                  read("/pastry/Chou", "", "200", body("XL", "2.1")),
                  read("/pastry/Chou", "", "200", body("XXL", "2.1")), 1, "response.body.size"),
            Arguments.of("a boolean's two values: two classes",
                  read("/pastry/Chou", "", "200", json("{\"available\":true}")),
                  read("/pastry/Chou", "", "200", json("{\"available\":false}")), 2, ""),
            Arguments.of("a boolean written as text: outside",
                  read("/pastry/Chou", "", "200", json("{\"available\":\"yes\"}")),
                  read("/pastry/Chou", "", "200", json("{\"available\":\"no\"}")), 1, "response.body.available"),
            Arguments.of("a field present, then absent: two classes",
                  read("/pastry/Chou", "", "200", json("{\"name\":\"Chou\"}")),
                  read("/pastry/Chou", "", "200", json("{}")), 2, ""),
            Arguments.of("prices within the bounds: one class", read("/pastry/Chou", "", "200", body("S", "0.01")),
                  read("/pastry/Chou", "", "200", body("S", "999.99")), 1, ""),
            Arguments.of("prices over the bound, one too long to parse: one class, noted",
                  read("/pastry/Chou", "", "200", body("S", "1000")),
                  read("/pastry/Chou", "", "200", body("S", LONG_NUMBER)), 1, "response.body.price"),
            Arguments.of("prices whose exponent no decimal holds: one class, noted",
                  read("/pastry/Chou", "", "200", body("S", "1e9999999999")),
                  read("/pastry/Chou", "", "200", body("S", "1e-9999999999")), 1, "response.body.price"),
            Arguments.of("a price of a scale past the safe range: outside, noted",
                  read("/pastry/Chou", "", "200", body("S", "1e-2000")),
                  read("/pastry/Chou", "", "200", body("S", "1000")), 1, "response.body.price"),
            Arguments.of("an enumerated number written 1, then 1.0: one class",
                  read("/pastry/Chou", "", "200", json("{\"portions\":1}")),
                  read("/pastry/Chou", "", "200", json("{\"portions\":1.0}")), 1, ""),
            Arguments.of("two enumerated numbers: two classes",
                  read("/pastry/Chou", "", "200", json("{\"portions\":1}")),
                  read("/pastry/Chou", "", "200", json("{\"portions\":2}")), 2, ""),
            Arguments.of("an enumerated number no decimal holds, then one not enumerated: one class, noted",
                  read("/pastry/Chou", "", "200", json("{\"portions\":1e9999999999}")),
                  read("/pastry/Chou", "", "200", json("{\"portions\":3}")), 1, "response.body.portions"),
            Arguments.of("an unbounded weight, however large: one class, allowed",
                  read("/pastry/Chou", "", "200", json("{\"weight\":1e9999999999}")),
                  read("/pastry/Chou", "", "200", json("{\"weight\":2.5}")), 1, ""),
            Arguments.of("a price written as text: outside", read("/pastry/Chou", "", "200", body("S", "\"cheap\"")),
                  read("/pastry/Chou", "", "200", body("S", "1000")), 1, "response.body.price"),
            Arguments.of("a nested field present, then absent: two classes",
                  read("/pastry/Chou", "", "200", json("{\"baker\":{\"email\":\"karim@example.com\"}}")),
                  read("/pastry/Chou", "", "200", json("{\"baker\":{}}")), 2, ""),
            Arguments.of("query counts within the bounds: one class",
                  read("/pastry/Chou", "count=3", "200", json("{}")),
                  read("/pastry/Chou", "count=7", "200", json("{}")), 1, ""),
            Arguments.of("a query count of another type and one over the bound: one class, noted",
                  read("/pastry/Chou", "count=abc", "200", json("{}")),
                  read("/pastry/Chou", "count=42", "200", json("{}")), 1, "request.parameters.count"),
            Arguments.of("two query sizes of the enumeration: two classes",
                  read("/pastry/Chou", "size=S", "200", json("{}")), read("/pastry/Chou", "size=L", "200", json("{}")),
                  2, ""),
            Arguments.of("a JSON body, then a text body: two classes", read("/pastry/Chou", "", "200", json("{}")),
                  read("/pastry/Chou", "", "200", Optional.of(new ObservedBody("{}", TEXT))), 2, ""),
            Arguments.of("an unreadable body carries no field: one class with an empty object",
                  read("/pastry/Chou", "", "200", json("{\"size")), read("/pastry/Chou", "", "200", json("{}")), 1, ""),
            Arguments.of("a status the contract does not declare reads no response field: one class",
                  read("/pastry/Chou", "", "500", body("S", "1")), read("/pastry/Chou", "", "500", body("XL", "1")), 1,
                  ""),
            Arguments.of("an order quantity of another type: outside, noted",
                  create("{\"pastry\":\"Chou\",\"quantity\":\"two\"}"),
                  create("{\"pastry\":\"Chou\",\"quantity\":false}"), 1, "request.body.quantity"),
            Arguments.of("two whole quantities: one class", create("{\"pastry\":\"Chou\",\"quantity\":2}"),
                  create("{\"pastry\":\"Eclair\",\"quantity\":12}"), 1, ""));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("pairs")
   void twoCallsFallInOneClassWhenEveryDeclaredFieldHasTheSamePartition(String rule, ObservedCall first,
         ObservedCall second, int classes, String outside) {
      List<ObservedCase> cases = new ObservedCalls(List.of(first, second)).casesFor(PASTRY).stream().toList();

      assertEquals(classes, cases.size());
      assertEquals(classes == 1 ? List.of(2) : List.of(1, 1),
            cases.stream().map(found -> found.calls().value()).toList());
      assertEquals(outside, outsideContract(cases.getFirst().candidate()));
   }

   @Test
   void theCandidateOfAClassIsItsFirstCallNamedAfterTheTechniqueAndCitingTrafficDedup() {
      ObservedCases cases = new ObservedCalls(List.of(read("/pastry/Millefeuille", "", "200", body("L", "4.5")),
            read("/pastry/Eclair", "", "200", body("L", "3.2")), read("/pastry/Chou", "", "200", Optional.empty())))
            .casesFor(PASTRY);

      Example first = cases.candidates().stream().findFirst().orElseThrow();
      assertEquals(List.of("traffic-1", "traffic-2"), cases.candidates().stream().map(Example::name).toList());
      Map<String, ExampleValue> parameters = new LinkedHashMap<>();
      first.request().parameters().forEach(parameters::put);
      assertEquals(Map.of("name", new ExampleValue("\"Millefeuille\"")), parameters);
      assertEquals(Optional.of(new AlgorithmRef("traffic.dedup", 1)), first.algorithm());
      assertEquals(List.of(2, 1), cases.stream().map(found -> found.calls().value()).toList());
      assertEquals(List.of(new ValueNote(ValuePath.responseBody(), "IncompleteExchange")),
            cases.candidates().stream().toList().get(1).values().notes());
   }

   @Test
   void aCandidateOutsideTheContractCarriesItsNoteBeforeItsIncompleteness() {
      Example candidate = new ObservedCalls(List.of(read("/pastry/Chou", "count=abc", "200", Optional.empty())))
            .casesFor(PASTRY).candidates().stream().findFirst().orElseThrow();

      assertEquals(List.of(new ValueNote(new ValuePath("request.parameters.count"), "OutsideContract"),
            new ValueNote(ValuePath.responseBody(), "IncompleteExchange")), candidate.values().notes());
   }

   @Test
   void aCallCountStartsAtOne() {
      org.junit.jupiter.api.Assertions.assertThrows(IllegalArgumentException.class, () -> new CallCount(0));
      assertEquals(new CallCount(2), CallCount.one().plusOne());
   }

   private static String outsideContract(Example candidate) {
      return String.join(", ", candidate.values().notes().stream()
            .filter(note -> ValueNote.OUTSIDE_CONTRACT.equals(note.reason())).map(note -> note.path().text()).toList());
   }

   private static Optional<ObservedBody> body(String size, String price) {
      return json("{\"name\":\"Chou\",\"size\":\"" + size + "\",\"price\":" + price + "}");
   }

   private static Optional<ObservedBody> json(String content) {
      return Optional.of(new ObservedBody(content, JSON));
   }

   private static ObservedCall read(String path, String query, String status, Optional<ObservedBody> body) {
      return new ObservedCall(
            new ObservedRequest(new CallTarget("GET", path), new ObservedInput(query, Optional.empty())),
            new ObservedResponse(status, body));
   }

   private static ObservedCall create(String body) {
      return new ObservedCall(new ObservedRequest(new CallTarget("POST", "/order"), new ObservedInput("", json(body))),
            new ObservedResponse("201", Optional.empty()));
   }

   private static RestContract pastryContract() {
      SchemaSpec text = scalar("string", EnumeratedValues.none(), NumericRange.none());
      EnumeratedValues sizes = new EnumeratedValues(List.of(quoted("S"), quoted("M"), quoted("L")));
      SchemaSpec pastry = object(Map.of("name", text, "size", scalar("string", sizes, NumericRange.none()), "price",
            scalar("number", EnumeratedValues.none(),
                  new NumericRange(Optional.of(bound("0.01")), Optional.of(bound("999.99")))),
            "available", scalar("boolean", EnumeratedValues.none(), NumericRange.none()), "portions",
            scalar("number", new EnumeratedValues(List.of(new ExampleValue("1"), new ExampleValue("2"))),
                  NumericRange.none()),
            "weight", scalar("number", EnumeratedValues.none(), NumericRange.none()), "baker",
            object(Map.of("email", text))));
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name", text);
      parameters.put("size", scalar("string", sizes, NumericRange.none()));
      parameters.put("count", scalar("integer", EnumeratedValues.none(),
            new NumericRange(Optional.of(bound("1")), Optional.of(bound("10")))));
      ContractOperation read = new ContractOperation(new OperationKey("GET /pastry/{name}"),
            new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()),
                  new ResponseSpecs(List.of(new ResponseSpec("200", Optional
                        .of(new DeclaredContent(JSON, new BodySpec(Optional.of(pastry), DeclaredExamples.none()))))))));
      ContractOperation create = new ContractOperation(new OperationKey("POST /order"),
            new OperationSpec(
                  new RequestSpec(ParameterSpecs.none(),
                        Optional.of(object(Map.of("pastry", text, "quantity",
                              scalar("integer", EnumeratedValues.none(), NumericRange.none()))))),
                  new ResponseSpecs(List.of(new ResponseSpec("201", Optional.empty())))));
      return new RestContract(ApiIdentity.of("API Pastry", "2.0"),
            new ContractPaths(new ContractOperations(List.of(read, create)), new UnresolvedReferences(List.of())));
   }

   private static NumericBound bound(String value) {
      return new NumericBound(new BigDecimal(value), false);
   }

   private static SchemaSpec scalar(String type, EnumeratedValues values, NumericRange range) {
      return new SchemaSpec(new DeclaredValues(Optional.empty(), values),
            new SchemaStructure(SchemaType.of(type), SchemaMembers.none()),
            new SchemaConstraints(range, Optional.empty()));
   }

   private static SchemaSpec object(Map<String, SchemaSpec> properties) {
      SequencedMap<String, SchemaSpec> byName = new LinkedHashMap<>();
      properties.keySet().stream().sorted().forEach(name -> byName.put(name, properties.get(name)));
      return new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("object"), new SchemaMembers(new Properties(byName), Optional.empty())));
   }

   private static ExampleValue quoted(String text) {
      return new ExampleValue("\"" + text + "\"");
   }
}
