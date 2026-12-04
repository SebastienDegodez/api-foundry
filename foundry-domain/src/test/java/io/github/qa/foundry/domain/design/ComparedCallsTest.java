package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * A contract compared with its traffic field by field (E2.9, E2.10, E2.11):
 * what each rule of the catalogue finds, on what share of the calls, with what
 * evidence, and what hostile traffic never makes it do (§11 Données).
 */
class ComparedCallsTest {
   private static final MediaType JSON = new MediaType("application/json");
   private static final String CREATE = "POST /shops/{shopId}/orders";
   private static final String ORDER = "{\"customer\":{\"id\":\"C-1\",\"email\":\"lea@example.com\"}}";
   private static final String ANSWER = "{\"status\":\"PAID\"}";

   @Test
   void anOperationNoCallReachedAndOneInLineWithItsContractAreNotListed() {
      ContractDivergences divergences = compare(call("POST", "/shops/1/orders", "", ORDER, 201, ANSWER),
            call("GET", "/elsewhere", "", "", 404, ""));

      assertEquals(List.of(), divergences.operations());
   }

   @Test
   void eachRuleFindsItsDivergenceInTheOrderOfTheCall() {
      List<String> found = divergences(compare(call("POST", "/shops/abc/orders", "page=x&debug=1",
            "{\"customer\":{\"id\":7},\"tags\":{},\"total\":101,\"size\":\"XL\",\"count\":1.0,\"extra\":null}", 201,
            "{\"status\":null}", "x-request-id", "content-type", "x-order-version", "Access-Control-Allow-Origin")));

      assertEquals(List.of("request query debug query-parameter-not-declared 1/1",
            "request path shopId value-outside-type 1/1", "request query page value-outside-type 1/1",
            "request body customer.id value-outside-type 1/1", "request body customer.email required-field-absent 1/1",
            "request body tags value-outside-type 1/1", "request body total value-outside-bounds 1/1",
            "request body size value-outside-enum 1/1", "request body extra field-not-declared 1/1",
            "201 header x-request-id header-not-declared 1/1", "201 body status value-outside-type 1/1"), found);
   }

   @Test
   void aStatusIsDeclaredByItsCodeItsRangeOrDefaultAndTheFieldsOfAnUndeclaredOneAreNotJudged() {
      List<String> found = divergences(compare(call("POST", "/shops/1/orders", "", ORDER, 409, "{}", "x-refusal"),
            call("POST", "/shops/1/orders", "", ORDER, 500, "{\"status\":1}", "x-request-id"),
            call("DELETE", "/shops/1", "", "", 503, "", "x-request-id")));

      assertEquals(List.of("500 status  status-not-declared 1/2", "503 header x-request-id header-not-declared 1/1"),
            found);
   }

   @Test
   void aRequiredFieldIsAbsentOnlyFromAnObjectThatIsThereAndAnObjectGivenAnotherValueIsOutsideItsType() {
      List<String> found = divergences(compare(call("POST", "/shops/1/orders", "", "{\"total\":1}", 201, ANSWER),
            call("POST", "/shops/1/orders", "", "{\"customer\":\"C-1\"}", 201, ANSWER),
            call("POST", "/shops/1/orders", "", "{\"customer\":{},\"tags\":[1]}", 201, ANSWER)));

      assertEquals(List.of("request body customer required-field-absent 1/3",
            "request body customer value-outside-type 1/3", "request body customer.id required-field-absent 1/1",
            "request body customer.email required-field-absent 1/1"), found);
   }

   @Test
   void theProportionOfABodyFieldIsTakenOnTheCallsThatCarriedThatBodyAsAJsonObject() {
      ContractDivergences divergences = compare(
            call("POST", "/shops/1/orders", "", "{\"customer\":{\"id\":\"C-1\"}}", 201, ANSWER),
            call("POST", "/shops/1/orders", "", "", 201, ANSWER),
            call("POST", "/shops/1/orders", "", "[1,2]", 201, ANSWER),
            plain(call("POST", "/shops/1/orders", "", "{\"customer\":{}}", 201, ANSWER)),
            call("POST", "/shops/1/orders", "", ORDER, 201, "{\"status\":\"PAID\",\"note\":1}"));

      assertEquals(
            List.of("request body customer.email required-field-absent 1/2", "201 body note field-not-declared 1/5"),
            divergences(divergences));
      assertEquals(List.of(5, 0), List.of(operation(divergences).calls(), operation(divergences).unreadCalls()));
   }

   @Test
   void evidenceListsTheFirstThreeTracesAndCountsTheOthersWithoutTrace() {
      List<ComparedCall> calls = new ArrayList<>();
      IntStream.rangeClosed(1, 5).forEach(index -> calls.add(
            traced(call("POST", "/shops/1/orders", "debug=1", ORDER, 201, ANSWER), index == 2 ? "" : "t" + index)));

      ListedDivergence divergence = operation(compare(calls.toArray(ComparedCall[]::new))).divergences().getFirst();

      assertEquals(List.of(5, List.of("t1", "t3", "t4"), 2),
            List.of(divergence.tally().calls(), divergence.tally().evidence(), divergence.tally().unlistedEvidence()));
      assertEquals(Optional.empty(), divergence.tally().declared());
   }

   @Test
   void aValueDivergenceNamesAtMostFiveValuesAndWithholdsWhatCouldBeASecret() {
      List<String> statuses = List.of("\"A\"", "\"B\"", "\"A\"", "\"C\"", "\"D\"", "\"E\"", "\"F\"", "\"G\"",
            "\"****\"", "\"" + "S".repeat(63) + "\"", "\"AKIAABCDEFGHIJKLMNOP\"");
      ComparedCall[] calls = statuses.stream()
            .map(status -> call("POST", "/shops/1/orders", "", ORDER, 201, "{\"status\":" + status + "}"))
            .toArray(ComparedCall[]::new);

      DivergenceTally tally = operation(compare(calls)).divergences().getFirst().tally();

      assertEquals(List.of(new ValueCount("\"A\"", 2), new ValueCount("\"B\"", 1), new ValueCount("\"C\"", 1),
            new ValueCount("\"D\"", 1), new ValueCount("\"E\"", 1)), tally.values());
      assertEquals(List.of(11, 2, 3), List.of(tally.calls(), tally.otherValues(), tally.withheldValues()));
      assertEquals(Optional.of(List.of(false, "string", "email", List.of("\"PENDING\"", "\"PAID\""))), tally.declared()
            .map(declared -> List.of(declared.required(), declared.type(), declared.format(), declared.enumeration())));
   }

   @Test
   void aValueOnAFieldNamedLikeACredentialAndAPathOrQueryValueAreNeverNamed() {
      DivergenceTally total = operation(compare(call("POST", "/shops/1/orders", "",
            "{\"customer\":{\"id\":\"C-1\",\"email\":\"lea@example.com\"},\"total\":-1}", 201, ANSWER))).divergences()
            .getFirst().tally();
      DivergenceTally page = operation(compare(call("POST", "/shops/1/orders", "page=abc", ORDER, 201, ANSWER)))
            .divergences().getFirst().tally();

      assertEquals(List.of(List.of(new ValueCount("-1", 1)), List.of(), 1),
            List.of(total.values(), page.values(), page.withheldValues()));
      assertEquals(List.of(Optional.empty(), Optional.empty(), Optional.empty(), Optional.of("\"x\"")),
            List.of(NamedValue.of("customer.apiToken", new ExampleValue("\"x\"")).json(),
                  NamedValue.of("Session-Cookie", new ExampleValue("\"x\"")).json(),
                  NamedValue.of("note", new ExampleValue("\"password: hunter22\"")).json(),
                  NamedValue.of("note", new ExampleValue("\"x\"")).json()));
   }

   @Test
   void aQueryValueIsReadAsItsParameterTypeReadsItAndAPathParameterNameIsNoUndeclaredQueryParameter() {
      List<String> found = divergences(
            compare(call("POST", "/shops/1/orders", "shopId=2&sort=up&page=3", ORDER, 201, ANSWER),
                  call("POST", "/shops/1/orders", "sort=desc", ORDER, 201, ANSWER)));

      assertEquals(List.of("request query sort value-outside-enum 1/2"), found);
   }

   @Test
   void aValueOfSixtyFourCharactersIsNamedAndAPlaceholderIsNoSecret() {
      String longest = "\"" + "S".repeat(NamedValue.LONGEST - 2) + "\"";

      assertEquals(
            List.of(Optional.of(longest), Optional.of("\"password: changeme\""), Optional.of("\"token <token>\"")),
            List.of(NamedValue.of("status", new ExampleValue(longest)).json(),
                  NamedValue.of("note", new ExampleValue("\"password: changeme\"")).json(),
                  NamedValue.of("note", new ExampleValue("\"token <token>\"")).json()));
   }

   @Test
   void aBodyOfExactlyTheLargestSizeIsRead() {
      String body = "{\"note\":\"" + "x".repeat(ObservedObject.LARGEST - 11) + "\"}";

      assertEquals(List.of(ObservedObject.LARGEST, 1),
            List.of(body.length(), ObservedObject.read(new ExampleValue(body)).orElseThrow().names().size()));
   }

   @Test
   void aNestedFieldIsJudgedOnTheCallsWhereItsObjectWasPresent() {
      List<String> found = divergences(compare(call("POST", "/shops/1/orders", "", "{\"total\":1}", 201, ANSWER),
            call("POST", "/shops/1/orders", "", "{\"customer\":{\"id\":\"C\"}}", 201, ANSWER),
            call("POST", "/shops/1/orders", "", ORDER, 201, ANSWER)));

      assertEquals(List.of("request body customer required-field-absent 1/3",
            "request body customer.email required-field-absent 1/2"), found);
   }

   @Test
   void aDivergenceCountsACallOnceSoThatItNeverConcernsMoreCallsThanItWasJudgedOn() {
      SchemaSpec holder = Schemas.object("a", Schemas.object("c", Schemas.scalar("string")));
      RestContract dotted = contract(operation("POST /dotted", new ParameterSpecs(new LinkedHashMap<>()), holder,
            List.of(response("200", Schemas.object())), DeclaredHeaders.none()));

      ContractDivergences divergences = new ComparedCalls(
            List.of(call("POST", "/dotted", "", "{\"a\":{\"b\":1},\"a.b\":2}", 200, "{}"),
                  call("POST", "/dotted", "", "{\"a.b\":2}", 200, "{}")))
            .compare(dotted, new PathDecisions(List.of()));

      assertEquals(List.of("request body a.b field-not-declared 1/1", "request body a.b field-not-declared 2/2"),
            divergences(divergences));
   }

   @Test
   void aCallWhoseBodyIsNotReadKeepsWhatItShowsBesidesItsBody() {
      ContractDivergences divergences = compare(
            call("POST", "/shops/1/orders", "debug=1", "{\"customer\":", 500, ANSWER, "x-request-id"),
            call("POST", "/shops/1/orders", "", ORDER, 201, "{\"status\":", "x-request-id"));

      assertEquals(List.of("500 status  status-not-declared 1/2",
            "request query debug query-parameter-not-declared 1/2", "201 header x-request-id header-not-declared 1/1"),
            divergences(divergences));
      assertEquals(2, operation(divergences).unreadCalls());
   }

   @Test
   void aNameThatReadsAsAValueIsCountedNeverListed() {
      OperationTally tally = operation(compare(call("POST", "/shops/1/orders", "sk_test_abc=1&debug=1",
            "{\"customer\":{\"id\":\"C\",\"email\":\"e\"},\"9f86d081884c7d659a2feaa0c55ad015\":1,"
                  + "\"3f2504e0-4f89-11d3-9a0c-0305e82c3301\":1,\"4111111111111111\":1,"
                  + "\"aB3dE5gH7jK9mN1pQ3sT5vX7z\":1}",
            201, ANSWER)));

      assertEquals(List.of(List.of("debug"), 5),
            List.of(tally.divergences().stream().map(divergence -> divergence.key().place().field().path()).toList(),
                  tally.unnamedFields()));
   }

   @Test
   void anObjectOrAnArrayIsNeverNamedNorAValueOnAFieldNamedLikeACredentialInAnyCase() {
      List<String> credentials = List.of("userPwd", "accessToken", "card.cvv", "pin", "passphrase", "otp_code",
            "customer-ssn", "accessKey", "x-api-key", "clientSecrets", "PRIVATE_KEY", "_pwd", "user.api.key",
            "newpassword", "userpassword", "password1", "newPassword2", "apitoken", "clientsecret", "XApiKey",
            "tokenizer", "pins", "OTP", "cv-v");

      assertEquals(List.of(Optional.empty(), Optional.empty()),
            List.of(NamedValue.of("status", new ExampleValue("{\"a\":1}")).json(),
                  NamedValue.of("status", new ExampleValue("[1]")).json()));
      assertEquals(List.of(), credentials.stream().filter(field -> !NamedValue.credential(field)).toList());
      assertEquals(List.of("shipping", "pinned", "options", "status", "spinner", "unpinned"),
            List.of("shipping", "pinned", "options", "status", "spinner", "unpinned").stream()
                  .filter(field -> !NamedValue.credential(field)).toList());
   }

   @Test
   void hostileCallsAreCountedUnreadNeverFailingTheList() {
      ContractDivergences divergences = compare(
            call("POST", "/shops/1/orders", "", "{\"customer\":{\"id\":", 201, ANSWER),
            call("POST", "/shops/1/orders", "", "{\"customer\":{\"id\":\"C\"},}", 201, ANSWER), call("POST",
                  "/shops/1/orders", "", "{\"note\":\"" + "x".repeat(ObservedObject.LARGEST) + "\"}", 201, ANSWER),
            call("POST", "/shops/1/orders", "", "{\"total\":1e9999999999}", 201, ANSWER));

      assertEquals(
            List.of("request body customer required-field-absent 1/1", "request body total value-outside-bounds 1/1"),
            divergences(divergences));
      assertEquals(List.of(4, 3), List.of(operation(divergences).calls(), operation(divergences).unreadCalls()));
   }

   @Test
   void namesThatAreNotPlainOrLookLikeASecretAndNamesBeyondTheBoundsAreCountedNeverListed() {
      String members = IntStream.rangeClosed(1, ObservedObject.MOST_MEMBERS + 4)
            .mapToObj(index -> "\"m" + index + "\":1").collect(Collectors.joining(","));
      String query = IntStream.rangeClosed(1, CallComparison.MOST_NAMES + 2).mapToObj(index -> "q" + index + "=1")
            .collect(Collectors.joining("&"));
      List<String> headers = IntStream.rangeClosed(1, CallComparison.MOST_NAMES + 1).mapToObj(index -> "x-h" + index)
            .collect(Collectors.toCollection(ArrayList::new));
      headers.add(0, "ghp_0123456789abcdefghijABCDEFGHIJ012345");

      OperationTally tally = operation(compare(call("POST", "/shops/1/orders", query + "&a%20b=1",
            "{\"customer\":{\"id\":\"C-1\",\"email\":\"e\",\"" + "n".repeat(65) + "\":1}," + members + "}", 201, ANSWER,
            headers.toArray(String[]::new))));

      assertEquals(
            List.of(FoundDivergences.MOST_LISTED,
                  CallComparison.MOST_NAMES + ObservedObject.MOST_MEMBERS - 1 + CallComparison.MOST_NAMES - 1
                        - FoundDivergences.MOST_LISTED,
                  3 + 1 + 5 + 1 + 2),
            List.of(tally.divergences().size(), tally.unlisted(), tally.unnamedFields()));
      assertEquals(DivergenceImpact.NON_BREAKING, tally.impact());
   }

   @Test
   void anObjectNestedDeeperThanSixteenLevelsIsNotWalked() {
      SchemaSpec schema = Schemas.object("leaf", Schemas.scalar("integer"));
      String body = "{\"leaf\":\"x\"}";
      for (int level = 0; level < BodyComparison.DEEPEST; level++) {
         schema = Schemas.object("child", schema);
         body = "{\"child\":" + body + "}";
      }
      RestContract deep = contract(operation("POST /deep", new ParameterSpecs(new LinkedHashMap<>()), schema,
            List.of(response("200", Schemas.object())), DeclaredHeaders.none()));

      ContractDivergences shallow = new ComparedCalls(List
            .of(call("POST", "/deep", "", body.replace("{\"child\":{\"leaf\":\"x\"}}", "{\"leaf\":\"x\"}"), 200, "{}")))
            .compare(deep, new PathDecisions(List.of()));
      ContractDivergences deeper = new ComparedCalls(List.of(call("POST", "/deep", "", body, 200, "{}"))).compare(deep,
            new PathDecisions(List.of()));

      assertEquals(List.of(1, 0), List.of(shallow.operations().size(), deeper.operations().size()));
   }

   @Test
   void anOperationDivergesBreakinglyWhenOneOfItsDivergencesBreaksTheContract() {
      assertEquals(List.of("breaking", "non-breaking"), List.of(
            operation(compare(call("POST", "/shops/1/orders", "debug=1", "{}", 201, ANSWER))).impact().identifier(),
            operation(compare(call("POST", "/shops/1/orders", "debug=1", ORDER, 201, ANSWER))).impact().identifier()));
   }

   @Test
   void theRuleCatalogueHasThreeLevelsAndCitesTheClassifier() {
      assertEquals("diff.classifier v1", DivergenceRule.ALGORITHM.text());
      assertEquals(
            List.of("required-field-absent breaking error", "value-outside-type breaking error",
                  "value-outside-enum breaking error", "value-outside-bounds breaking error",
                  "status-not-declared non-breaking warning", "header-not-declared non-breaking info",
                  "query-parameter-not-declared non-breaking info", "field-not-declared non-breaking info"),
            List.of(DivergenceRule.values()).stream()
                  .map(rule -> rule.identifier() + " " + rule.impact().identifier() + " " + rule.level().identifier())
                  .toList());
   }

   private static ContractDivergences compare(ComparedCall... calls) {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("shopId", Schemas.scalar("integer"));
      parameters.put("page", Schemas.scalar("integer"));
      parameters.put("sort", Schemas.enumerated("string", "\"asc\"", "\"desc\""));
      SchemaSpec customer = required(
            Schemas
                  .object("id", Schemas.scalar("string"), "email",
                        new SchemaSpec(DeclaredValues.none(),
                              new SchemaStructure(new SchemaType("string", "email"), SchemaMembers.none()))),
            "id", "email");
      SchemaSpec order = required(
            Schemas.object("customer", customer, "tags", Schemas.array(Schemas.scalar("string")), "total",
                  Schemas.bounded("number", Schemas.inclusive("0"), Schemas.inclusive("100")), "size",
                  Schemas.enumerated("string", "\"S\"", "\"M\""), "count", Schemas.enumerated("number", "1")),
            "customer");
      SchemaSpec answer = Schemas.object("status", Schemas.enumerated("string", "\"PENDING\"", "\"PAID\""));
      RestContract contract = contract(
            operation("GET /shops/{shopId}", new ParameterSpecs(parameters), Schemas.object(),
                  List.of(response("200", answer)), DeclaredHeaders.none()),
            operation(CREATE, new ParameterSpecs(parameters), order,
                  List.of(response("201", answer), new ResponseSpec("4XX", Optional.empty())),
                  new DeclaredHeaders(Map.of("201", List.of("X-Order-Version"), "4XX", List.of("x-refusal")))),
            operation("DELETE /shops/{shopId}", new ParameterSpecs(parameters), Schemas.object(),
                  List.of(new ResponseSpec("default", Optional.empty())), DeclaredHeaders.none()));
      return new ComparedCalls(List.of(calls)).compare(contract, new PathDecisions(List.of()));
   }

   private static SchemaSpec required(SchemaSpec object, String... names) {
      Properties properties = object.structure().members().properties();
      SequencedMap<String, SchemaSpec> byName = new LinkedHashMap<>();
      properties.names().forEach(name -> byName.put(name, properties.schema(name).orElseThrow()));
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(byName, List.of(names)), Optional.empty())));
   }

   private static ContractOperation operation(String key, ParameterSpecs parameters, SchemaSpec body,
         List<ResponseSpec> responses, DeclaredHeaders headers) {
      return new ContractOperation(new OperationKey(key),
            new OperationSpec(new RequestSpec(parameters, Optional.of(body)), new ResponseSpecs(responses, headers)));
   }

   private static ResponseSpec response(String status, SchemaSpec schema) {
      return new ResponseSpec(status,
            Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(schema), DeclaredExamples.none()))));
   }

   private static RestContract contract(ContractOperation... operations) {
      return new RestContract(ApiIdentity.of("Shop API", "1.0"),
            new ContractPaths(new ContractOperations(List.of(operations)), new UnresolvedReferences(List.of())));
   }

   private static ComparedCall call(String method, String path, String query, String body, int status, String answer,
         String... headers) {
      return new ComparedCall(
            new ObservedCall(
                  new ObservedRequest(new CallTarget(method, path), new ObservedInput(query, body(body, JSON))),
                  new ObservedResponse(String.valueOf(status), body(answer, JSON))),
            new CallTrail(Optional.empty(), List.of(headers)));
   }

   private static ComparedCall traced(ComparedCall call, String trace) {
      return new ComparedCall(call.call(),
            new CallTrail(Optional.of(trace).filter(text -> !text.isEmpty()), call.trail().headers()));
   }

   /** The call, its request body sent as text. */
   private static ComparedCall plain(ComparedCall call) {
      ObservedRequest request = call.call().request();
      return new ComparedCall(new ObservedCall(
            new ObservedRequest(request.target(),
                  new ObservedInput(request.input().query(),
                        request.input().body()
                              .map(body -> new ObservedBody(body.content(), new MediaType("text/plain"))))),
            call.call().response()), call.trail());
   }

   private static Optional<ObservedBody> body(String content, MediaType type) {
      return Optional.of(content).filter(text -> !text.isEmpty()).map(text -> new ObservedBody(text, type));
   }

   private static OperationTally operation(ContractDivergences divergences) {
      return divergences.operations().getFirst().tally();
   }

   private static List<String> divergences(ContractDivergences divergences) {
      return divergences.operations().stream()
            .flatMap(operation -> operation.tally().divergences().stream()
                  .map(divergence -> String.join(" ", divergence.key().place().part(),
                        divergence.key().place().field().location().identifier(),
                        divergence.key().place().field().path(), divergence.key().rule().identifier(),
                        divergence.tally().calls() + "/" + operation.tally().of(divergence))))
            .toList();
   }
}
