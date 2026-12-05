package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * How an observed call finds its operation among the operations of a contract
 * and which values its candidate keeps (E2.3): technical cases the acceptance
 * criteria do not decide one by one (matching of path templates, query
 * decoding), swept here.
 */
class ObservedCallsTest {
   private static final MediaType JSON = new MediaType("application/json");
   private static final RestContract PASTRY = contract("GET /pastry", "GET /pastry/{name}", "GET /pastry/history",
         "PATCH /pastry/{name}", "GET /bakers/{baker}/pastry/{name}");

   @ParameterizedTest(name = "{0} {1} → {2}")
   @CsvSource({"GET, /pastry/Millefeuille, GET /pastry/{name}", "get, /pastry/Eclair, GET /pastry/{name}",
         "GET, /pastry/history, GET /pastry/history", "GET, /pastry, GET /pastry",
         "PATCH, /pastry/Tarte, PATCH /pastry/{name}",
         "GET, /bakers/karim/pastry/Flan, GET /bakers/{baker}/pastry/{name}", "GET, /pastry/, none",
         "GET, /pastry/Tarte/slices, none", "DELETE, /pastry/Tarte, none", "GET, /orders/42, none"})
   void aCallBelongsToTheOperationWhoseTemplateItMatchesAnExactPathFirst(String method, String path, String operation) {
      List<String> operations = calls(call(method, path, "", Optional.of("{}"))).casesFor(PASTRY).candidates().stream()
            .map(example -> example.operation().value()).toList();

      assertEquals("none".equals(operation) ? List.of() : List.of(operation), operations);
   }

   @Test
   void theCandidateKeepsThePathValuesTheQueryAndTheBodiesDecoded() {
      Example candidate = calls(call("GET", "/bakers/Jean%20Paul/pastry/Mille-feuille",
            "size=S&flavour=caf%C3%A9&size=M&empty=&flag&name=other", Optional.of("{\"name\":\"Mille-feuille\"}")))
            .casesFor(PASTRY).candidates().stream().findFirst().orElseThrow();

      assertEquals("baker=\"Jean Paul\" name=\"Mille-feuille\" size=\"S\" flavour=\"café\" empty=\"\" flag=\"\"",
            parameters(candidate));
      assertEquals(Optional.of(new ExampleValue("{\"name\":\"Mille-feuille\"}")), candidate.request().body());
      assertEquals(
            new ExampleResponse("200",
                  Optional.of(new Payload(JSON, Optional.of(new ExampleValue("{\"name\":\"Mille-feuille\"}"))))),
            candidate.response());
      assertEquals(List.of(), candidate.values().notes());
   }

   @Test
   void aBodyThatIsNotJsonIsWrittenAsAJsonString() {
      ObservedCall call = new ObservedCall(
            new ObservedRequest(new CallTarget("PATCH", "/pastry/Tarte"),
                  new ObservedInput("", Optional.of(new ObservedBody("size=S", new MediaType("text/plain"))))),
            new ObservedResponse("204", Optional.empty()));

      Example candidate = calls(call).casesFor(PASTRY).candidates().stream().findFirst().orElseThrow();

      assertEquals(Optional.of(new ExampleValue("\"size=S\"")), candidate.request().body());
      assertEquals(new ExampleResponse("204", Optional.empty()), candidate.response());
      assertEquals(List.of(new ValueNote(ValuePath.responseBody(), "IncompleteExchange")), candidate.values().notes());
   }

   @Test
   void candidatesAreNumberedPerOperationInTheOrderTheirClassAppears() {
      ObservedCalls calls = calls(call("GET", "/pastry/Eclair", "", Optional.of("{}")),
            call("GET", "/pastry", "", Optional.of("[]")),
            answered(call("GET", "/pastry/Tarte", "", Optional.empty()), "404"),
            call("GET", "/pastry/Chou", "", Optional.of("{}")));

      assertEquals(List.of("GET /pastry/{name} traffic-1", "GET /pastry traffic-1", "GET /pastry/{name} traffic-2"),
            calls.casesFor(PASTRY).candidates().stream()
                  .map(example -> example.operation().value() + " " + example.name()).toList());
      assertEquals(Technique.TRAFFIC,
            calls.casesFor(PASTRY).candidates().stream().findFirst().orElseThrow().technique());
   }

   @ParameterizedTest(name = "{0} ? {1} → {2}")
   @CsvSource(delimiter = '|', value = {"/pastry/50%|q=50%|name=\"50%\" q=\"50%\"",
         "/pastry/%zz|q=%zz&r=%|name=\"%zz\" q=\"%zz\" r=\"%\"",
         "/pastry/a+b|q=a+b&r=a%2Bb|name=\"a+b\" q=\"a b\" r=\"a+b\"",
         "/pastry/caf%C3%A9%|q=%C3%28|name=\"café%\" q=\"%C3%28\""})
   void aBadEscapeIsKeptAsObservedAndAPlusIsASpaceOnlyInTheQuery(String path, String query, String expected) {
      Example candidate = calls(call("GET", path, query, Optional.of("{}"))).casesFor(PASTRY).candidates().stream()
            .findFirst().orElseThrow();

      assertEquals(expected, parameters(candidate));
   }

   @Test
   void aContractKeepsAtMostAHundredClassesTheFirstToAppearStillCountsTheirCallsAndCountsTheCallsLeftOut() {
      List<ObservedCall> classes = java.util.stream.IntStream.rangeClosed(1, 101).mapToObj(
            index -> answered(call("GET", "/pastry/p" + index, "", Optional.empty()), String.valueOf(199 + index)))
            .toList();
      ObservedCalls calls = new ObservedCalls(java.util.stream.Stream
            .concat(classes.stream(), java.util.stream.Stream.of(classes.getFirst(), classes.get(99))).toList());

      ObservedCases observed = calls.casesFor(PASTRY);
      List<ObservedCase> cases = observed.stream().toList();

      assertEquals(List.of(100, "name=\"p1\"", 2, "name=\"p100\"", 2, 1L),
            List.of(cases.size(), parameters(cases.get(0).candidate()), cases.get(0).calls().value(),
                  parameters(cases.get(99).candidate()), cases.get(99).calls().value(), observed.leftOutCalls()));
   }

   private static String parameters(Example example) {
      StringBuilder text = new StringBuilder();
      example.request().parameters()
            .forEach((name, value) -> text.append(name).append('=').append(value.json()).append(' '));
      return text.toString().strip();
   }

   private static ObservedCall answered(ObservedCall call, String status) {
      return new ObservedCall(call.request(), new ObservedResponse(status, call.response().body()));
   }

   private static ObservedCalls calls(ObservedCall... calls) {
      return new ObservedCalls(List.of(calls));
   }

   private static ObservedCall call(String method, String path, String query, Optional<String> body) {
      return new ObservedCall(
            new ObservedRequest(new CallTarget(method, path),
                  new ObservedInput(query, body.map(content -> new ObservedBody(content, JSON)))),
            new ObservedResponse("200", body.map(content -> new ObservedBody(content, JSON))));
   }

   private static RestContract contract(String... operations) {
      SchemaSpec object = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("object"), SchemaMembers.none()));
      return new RestContract(ApiIdentity.of("API Pastry", "2.0"), new ContractPaths(
            new ContractOperations(List.of(operations).stream()
                  .map(key -> new ContractOperation(new OperationKey(key),
                        new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.empty()),
                              new ResponseSpecs(List.of(new ResponseSpec("200",
                                    Optional.of(new DeclaredContent(JSON,
                                          new BodySpec(Optional.of(object), DeclaredExamples.none())))))))))
                  .toList()),
            new UnresolvedReferences(List.of())));
   }

}
