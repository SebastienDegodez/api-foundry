package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.math.BigDecimal;
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * Which fields of a class of observed calls become Microcks expressions (E2.14)
 * and which masked values are replaced or noted to complete (E2.15). The
 * acceptance scenarios decide the rule on a {@code createdAt}, a
 * {@code requestId}, an email, an IBAN and a name; this sweep covers the forms,
 * the bounds on untrusted values, the fields that keep what was observed, an
 * echo of the request at any name and depth, an observed template and a team
 * space without seed.
 */
class UnstableAndMaskedFieldsTest {
   private static final MediaType JSON = new MediaType("application/json");
   private static final RestContract PAYMENTS = paymentsContract();
   private static final ValueResolution RESOLUTION = ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE,
         ValueLanguage.of("fr"), new SeededDrawSource());
   private static final String UUID_1 = "3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23";
   private static final String UUID_2 = "8ab99dbf-c8d8-4ff0-aa9e-18b0259449b7";

   static Stream<Arguments> stamps() {
      return Stream.of(
            Arguments.of("the same date and time on every call: kept", "2026-12-04T09:30:00Z", "2026-12-04T09:30:00Z",
                  "\"2026-12-04T09:30:00Z\""),
            Arguments.of("two dates and times: now", "2026-12-04T09:30:00Z", "2026-12-04T09:30:01.250+01:00",
                  "\"{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}\""),
            Arguments.of("two dates: now as a date", "2026-12-04", "2026-12-05", "\"{{ now(yyyy-MM-dd) }}\""),
            Arguments.of("two UUIDs: uuid", UUID_1, UUID_2, "\"{{ uuid() }}\""),
            Arguments.of("two nonces: a random string of the first one's length", "kDJV4s1VsqNfR7YKvn5e1rko",
                  "dE29vaAx5sQWXHLbsgipKn44", "\"{{ randomString(24) }}\""),
            Arguments.of("two free texts: the first kept", "Millefeuille", "Eclair", "\"Millefeuille\""),
            Arguments.of("a date and time, then a UUID: the first kept", "2026-12-04T09:30:00Z", UUID_1,
                  "\"2026-12-04T09:30:00Z\""),
            Arguments.of("texts of 15 characters are no nonce", "kDJV4s1VsqNfR7Y", "dE29vaAx5sQWXHL",
                  "\"kDJV4s1VsqNfR7Y\""),
            Arguments.of("texts without digit are no nonce", "abcdefghijklmnopq", "bcdefghijklmnopqr",
                  "\"abcdefghijklmnopq\""),
            Arguments.of("texts without letter are no nonce", "12345678901234567", "23456789012345678",
                  "\"12345678901234567\""),
            Arguments.of("texts with a space are no nonce", "kDJV4s1Vsq NfR7Y", "dE29vaAx5s QWXHL",
                  "\"kDJV4s1Vsq NfR7Y\""),
            Arguments.of("texts past 128 characters have no form", "a1".repeat(65), "b2".repeat(65),
                  "\"" + "a1".repeat(65) + "\""),
            Arguments.of("dates that do not exist are no date", "2026-13-45", "2026-14-46", "\"2026-13-45\""),
            Arguments.of("a T elsewhere is no date and time", "2026-12-0T409:30:00Z", "2026-12-0T509:30:00Z",
                  "\"2026-12-0T409:30:00Z\""),
            Arguments.of("a UUID, then one with a letter beyond f: two forms, the first kept", UUID_1,
                  UUID_2.replace('a', 'g'), "\"" + UUID_1 + "\""),
            Arguments.of("a UUID, then one without its dashes in place: two forms, the first kept", UUID_1,
                  UUID_2.replace("-", "") + "abcd", "\"" + UUID_1 + "\""));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("stamps")
   void aResponseFieldThatChangesWithinOneFormBecomesItsMicrocksExpression(String rule, String first, String second,
         String expected) {
      Example candidate = candidate(read("P-1", "{\"stamp\":\"" + first + "\"}"),
            read("P-1", "{\"stamp\":\"" + second + "\"}"));

      assertEquals(Optional.of(new ExampleValue(expected)), member(responseBody(candidate), "stamp"));
   }

   @Test
   void anExpressionIsTracedToMicrocksAndNumbersNeverBecomeOne() {
      Example candidate = candidate(read("P-1", "{\"stamp\":\"" + UUID_1 + "\",\"amount\":1}"),
            read("P-1", "{\"stamp\":\"" + UUID_2 + "\",\"amount\":2}"));

      assertEquals(List.of(
            new ValueTrace(new ValuePath("response.body.stamp"), new ExampleValue("\"{{ uuid() }}\""),
                  ValueOrigin.microcksExpression()),
            new ValueTrace(new ValuePath("request.parameters.id"), new ExampleValue("\"P-1\""), ValueOrigin.observed()),
            new ValueTrace(new ValuePath("response.body.amount"), new ExampleValue("1"), ValueOrigin.observed())),
            candidate.values().values());
      assertEquals(Optional.of(new ExampleValue("1")), member(responseBody(candidate), "amount"));
   }

   @Test
   void aFieldThatChangedOnceStaysUnstableAndOneThatTookTwoFormsStaysAsObserved() {
      Example candidate = candidate(read("P-1", "{\"stamp\":\"" + UUID_1 + "\",\"note\":\"" + UUID_1 + "\"}"),
            read("P-1", "{\"stamp\":\"" + UUID_2 + "\",\"note\":\"" + UUID_2 + "\"}"),
            read("P-1", "{\"stamp\":\"" + UUID_1 + "\",\"note\":\"free text\"}"),
            read("P-1", "{\"stamp\":\"" + UUID_2 + "\",\"note\":\"" + UUID_1 + "\"}"));

      assertEquals(Optional.of(new ExampleValue("\"{{ uuid() }}\"")), member(responseBody(candidate), "stamp"));
      assertEquals(Optional.of(new ExampleValue("\"" + UUID_1 + "\"")), member(responseBody(candidate), "note"));
   }

   @Test
   void aResponseFieldRepeatingThePathParameterItWasAskedForKeepsItsValue() {
      Example candidate = candidate(read(UUID_1, "{\"id\":\"" + UUID_1 + "\"}"),
            read(UUID_2, "{\"id\":\"" + UUID_2 + "\"}"));

      assertEquals(Optional.of(new ExampleValue("\"" + UUID_1 + "\"")), member(responseBody(candidate), "id"));
   }

   @Test
   void aResponseFieldRepeatingAPathParameterOfAnotherNameKeepsItsValue() {
      Example candidate = candidate(order(UUID_1, "{\"id\":\"" + UUID_1 + "\"}"),
            order(UUID_2, "{\"id\":\"" + UUID_2 + "\"}"));

      assertEquals(Optional.of(new ExampleValue("\"" + UUID_1 + "\"")), member(responseBody(candidate), "id"));
      assertEquals(List.of("request.parameters.orderId traffic", "response.body.id traffic"), origins(candidate));
   }

   @Test
   void aNestedResponseFieldRepeatingThePathParameterKeepsItsValue() {
      Example candidate = candidate(read(UUID_1, "{\"payment\":{\"id\":\"" + UUID_1 + "\"}}"),
            read(UUID_2, "{\"payment\":{\"id\":\"" + UUID_2 + "\"}}"));

      assertEquals("{\"payment\":{\"id\":\"" + UUID_1 + "\"}}", responseBody(candidate).json().replace(" ", ""));
      assertEquals(List.of("request.parameters.id traffic", "response.body.payment.id traffic"), origins(candidate));
   }

   @Test
   void anObservedTextHoldingATemplateIsKeptAndNotedSoThatNoOneTakesItForAnExpression() {
      Example candidate = candidate(read("P-1", "{\"note\":\"Hello {{ request.body }}\"}"));

      assertEquals(Optional.of(new ExampleValue("\"Hello {{ request.body }}\"")),
            member(responseBody(candidate), "note"));
      assertEquals(List.of(new ValueNote(new ValuePath("response.body.note"), "ObservedTemplate")),
            candidate.values().notes());
      assertEquals(List.of(), candidate(read("P-1", "{\"note\":\"Hello { request.body }\"}")).values().notes());
   }

   @ParameterizedTest(name = "a nonce in {0} stays as observed")
   @ValueSource(strings = {"code", "digest", "ref", "slot"})
   void aNonceStaysAsObservedWhenItsSchemaDeclaresAPatternAFormatAnEnumerationOrALengthItMayMiss(String field) {
      Example candidate = candidate(read("P-1", "{\"" + field + "\":\"kDJV4s1VsqNfR7YKvn5e1rko\"}"),
            read("P-1", "{\"" + field + "\":\"dE29vaAx5sQWXHLbsgipKn44\"}"));

      assertEquals(Optional.of(new ExampleValue("\"kDJV4s1VsqNfR7YKvn5e1rko\"")),
            member(responseBody(candidate), field));
   }

   @Test
   void aNonceWithinItsDeclaredLengthsBecomesARandomString() {
      Example candidate = candidate(read("P-1", "{\"label\":\"kDJV4s1VsqNfR7YKvn5e1rko\"}"),
            read("P-1", "{\"label\":\"dE29vaAx5sQWXHLbsgipKn44\"}"));

      assertEquals(Optional.of(new ExampleValue("\"{{ randomString(24) }}\"")),
            member(responseBody(candidate), "label"));
   }

   @Test
   void aRequestFieldThatChangesAtEveryCallKeepsItsValueAndAResponseFieldRepeatingItToo() {
      Example candidate = candidate(
            pay("{\"nonce\":\"" + UUID_1 + "\",\"email\":\"lea@example.com\"}", "{\"nonce\":\"" + UUID_1 + "\"}"),
            pay("{\"nonce\":\"" + UUID_2 + "\",\"email\":\"lea@example.com\"}", "{\"nonce\":\"" + UUID_2 + "\"}"));

      assertEquals(Optional.of(new ExampleValue("\"" + UUID_1 + "\"")),
            member(candidate.request().body().orElseThrow(), "nonce"));
      assertEquals(Optional.of(new ExampleValue("\"" + UUID_1 + "\"")), member(responseBody(candidate), "nonce"));
      assertEquals(List.of("request.body.email traffic", "request.body.nonce traffic", "response.body.nonce traffic"),
            origins(candidate));
   }

   @ParameterizedTest(name = "{0} is masked")
   @ValueSource(strings = {"***", "****************", "XXXX", "xxxx", "###", "•••", "*x#", "REDACTED", "redacted",
         "[REDACTED]", "<masked>", "(hidden)", "{removed}", "Filtered"})
   void aValueMadeOfMaskCharactersOrARedactionWordIsMasked(String text) {
      assertTrue(MaskedText.masks(ExampleValue.ofText(text)));
   }

   @ParameterizedTest(name = "{0} is not masked")
   @ValueSource(strings = {"", "**", "Léa", "x", "XXX", "xxx", "redacted-value", "**a"})
   void anyOtherValueIsNotMasked(String text) {
      assertFalse(MaskedText.masks(ExampleValue.ofText(text)));
   }

   @Test
   void onlyAJsonStringOfAtMost64CharactersIsLookedAt() {
      assertTrue(MaskedText.masks(ExampleValue.ofText("*".repeat(64))));
      assertFalse(MaskedText.masks(ExampleValue.ofText("*".repeat(65))));
      assertFalse(MaskedText.masks(new ExampleValue("1")));
   }

   @Test
   void aMaskedBodyFieldTakesTheValueTheResolutionGivesItOrIsNotedToComplete() {
      Example candidate = unmasked(
            pay("{\"email\":\"***\",\"name\":\"***\",\"quantity\":\"***\"}", "{\"nonce\":\"REDACTED\"}"));

      String email = member(candidate.request().body().orElseThrow(), "email").orElseThrow().text();
      assertTrue(email.endsWith("@example.com"), email);
      assertEquals(Optional.of(new ExampleValue("\"***\"")), member(candidate.request().body().orElseThrow(), "name"));
      assertTrue(member(candidate.request().body().orElseThrow(), "quantity").orElseThrow().isNumber());
      assertEquals(List.of("request.body.email generators.format v1", "request.body.quantity generators.format v1",
            "request.body.name traffic masked", "response.body.nonce traffic masked"), origins(candidate));
      assertEquals(
            List.of(new ValueNote(new ValuePath("request.body.name"), "MaskedValueToComplete"),
                  new ValueNote(new ValuePath("response.body.nonce"), "MaskedValueToComplete")),
            candidate.values().notes());
   }

   @Test
   void aMaskedValueTheResponseSendsBackTakesTheValueTheRequestTook() {
      Example candidate = unmasked(pay("{\"email\":\"***\",\"name\":\"Léa\",\"quantity\":1}", "{\"email\":\"***\"}"));

      ExampleValue sent = member(candidate.request().body().orElseThrow(), "email").orElseThrow();
      assertTrue(sent.text().endsWith("@example.com"), sent.json());
      assertEquals(Optional.of(sent), member(responseBody(candidate), "email"));
   }

   @Test
   void everyResponseMemberHoldingATemplateIsNotedDeclaredOrNot() {
      Example candidate = candidate(read("P-1",
            "{\"note\":\"{{ a }}\",\"extra\":\"{{ request.body }}\",\"meta\":{\"x\":\"{{ y }}\",\"n\":1},\"plain\":\"ok\"}"));

      assertEquals(List.of("response.body.note", "response.body.extra", "response.body.meta.x"),
            candidate.values().notes().stream().filter(note -> "ObservedTemplate".equals(note.reason()))
                  .map(note -> note.path().text()).toList());
   }

   @Test
   void withoutResolutionEveryMaskedBodyFieldIsKeptAndNotedToComplete() {
      ObservedCases cases = new ObservedCalls(List.of(pay("{\"email\":\"***\",\"name\":\"Léa\",\"quantity\":1}", "{}")))
            .casesFor(PAYMENTS);

      Example candidate = cases.unmasked(Optional.empty()).candidates().stream().findFirst().orElseThrow();

      assertTrue(cases.holdsMaskedValue());
      assertEquals(Optional.of(new ExampleValue("\"***\"")), member(candidate.request().body().orElseThrow(), "email"));
      assertEquals(List.of(new ValueNote(new ValuePath("request.body.email"), "MaskedValueToComplete")),
            candidate.values().notes());
   }

   @Test
   void aValueItsSchemaEnumeratesIsNotMasked() {
      ObservedCases cases = new ObservedCalls(List.of(pay("{\"grade\":\"***\"}", "{}"))).casesFor(PAYMENTS);

      assertFalse(cases.holdsMaskedValue());
   }

   @Test
   void aMaskedParameterKeepsItsValueAndAsksNoResolution() {
      ObservedCases cases = new ObservedCalls(List.of(read("P-1", "token=***", "{\"stamp\":\"" + UUID_1 + "\"}")))
            .casesFor(PAYMENTS);

      assertFalse(cases.holdsMaskedValue());
      assertSame(cases, cases.unmasked(Optional.of(RESOLUTION)));
      SequencedMap<String, ExampleValue> parameters = new LinkedHashMap<>();
      cases.candidates().stream().findFirst().orElseThrow().request().parameters().forEach(parameters::put);
      assertEquals(new ExampleValue("\"***\""), parameters.get("token"));
      assertTrue(origins(cases.candidates().stream().findFirst().orElseThrow())
            .contains("request.parameters.token traffic masked"));
   }

   @Test
   void aMaskedPathParameterIsTracedMaskedNotAsTraffic() {
      Example candidate = candidate(read("***", "{\"stamp\":\"" + UUID_1 + "\"}"));

      assertTrue(origins(candidate).contains("request.parameters.id traffic masked"), origins(candidate).toString());
   }

   @Test
   void theSameTrafficAndSeedGiveTheSameSyntheticValues() {
      ObservedCall call = pay("{\"email\":\"***\",\"name\":\"Léa\",\"quantity\":1}", "{}");

      assertEquals(unmasked(call).request().body(), unmasked(call).request().body());
   }

   private static Example candidate(ObservedCall... calls) {
      return new ObservedCalls(Arrays.asList(calls)).casesFor(PAYMENTS).candidates().stream().findFirst().orElseThrow();
   }

   private static Example unmasked(ObservedCall call) {
      return new ObservedCalls(List.of(call)).casesFor(PAYMENTS).unmasked(Optional.of(RESOLUTION)).candidates().stream()
            .findFirst().orElseThrow();
   }

   private static ExampleValue responseBody(Example candidate) {
      return candidate.response().payload().orElseThrow().body().orElseThrow();
   }

   private static Optional<ExampleValue> member(ExampleValue body, String name) {
      return JsonMembers.of(body.json()).member(name).map(ExampleValue::new);
   }

   private static ObservedCall read(String id, String body) {
      return read(id, "", body);
   }

   private static ObservedCall read(String id, String query, String body) {
      return new ObservedCall(
            new ObservedRequest(new CallTarget("GET", "/payments/" + id), new ObservedInput(query, Optional.empty())),
            new ObservedResponse("200", Optional.of(new ObservedBody(body, JSON))));
   }

   private static ObservedCall order(String id, String body) {
      return new ObservedCall(
            new ObservedRequest(new CallTarget("GET", "/orders/" + id), new ObservedInput("", Optional.empty())),
            new ObservedResponse("200", Optional.of(new ObservedBody(body, JSON))));
   }

   private static ObservedCall pay(String request, String response) {
      return new ObservedCall(
            new ObservedRequest(new CallTarget("POST", "/payments"),
                  new ObservedInput("", Optional.of(new ObservedBody(request, JSON)))),
            new ObservedResponse("201", Optional.of(new ObservedBody(response, JSON))));
   }

   /**
    * Reading a payment answers free text fields, whatever form traffic gives them,
    * and an amount; it takes a token in its query. Paying sends an email, a name,
    * a nonce and a quantity from 1 to 10, and answers the nonce.
    */
   private static RestContract paymentsContract() {
      SchemaSpec text = scalar(SchemaType.of("string"), NumericRange.none());
      SequencedMap<String, SchemaSpec> payment = new LinkedHashMap<>();
      payment.put("id", text);
      payment.put("stamp", text);
      payment.put("note", text);
      payment.put("amount", scalar(SchemaType.of("number"), NumericRange.none()));
      payment.put("code", constrained(SchemaType.of("string"), DeclaredValues.none(),
            new SchemaConstraints(NumericRange.none(), LengthRange.none(), Optional.of("^[A-Za-z0-9]{24}$"))));
      payment.put("digest", scalar(new SchemaType("string", "byte"), NumericRange.none()));
      payment.put("ref",
            constrained(SchemaType.of("string"), DeclaredValues.none(), new SchemaConstraints(NumericRange.none(),
                  new LengthRange(Optional.empty(), Optional.of(20)), Optional.empty())));
      payment.put("slot",
            constrained(SchemaType.of("string"),
                  new DeclaredValues(Optional.empty(),
                        new EnumeratedValues(List.of(ExampleValue.ofText("kDJV4s1VsqNfR7YKvn5e1rko"),
                              ExampleValue.ofText("dE29vaAx5sQWXHLbsgipKn44")))),
                  SchemaConstraints.none()));
      payment.put("label",
            constrained(SchemaType.of("string"), DeclaredValues.none(), new SchemaConstraints(NumericRange.none(),
                  new LengthRange(Optional.of(8), Optional.of(64)), Optional.empty())));
      SequencedMap<String, SchemaSpec> nested = new LinkedHashMap<>();
      nested.put("id", text);
      payment.put("payment", object(nested));
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("id", text);
      parameters.put("token", text);
      SequencedMap<String, SchemaSpec> order = new LinkedHashMap<>();
      order.put("email", scalar(new SchemaType("string", "email"), NumericRange.none()));
      order.put("name", text);
      order.put("nonce", text);
      order.put("quantity",
            scalar(SchemaType.of("integer"), new NumericRange(Optional.of(new NumericBound(BigDecimal.ONE, false)),
                  Optional.of(new NumericBound(BigDecimal.TEN, false)))));
      SequencedMap<String, SchemaSpec> paid = new LinkedHashMap<>();
      paid.put("nonce", text);
      paid.put("email", scalar(new SchemaType("string", "email"), NumericRange.none()));
      order.put("grade",
            constrained(SchemaType.of("string"),
                  new DeclaredValues(Optional.empty(),
                        new EnumeratedValues(List.of(ExampleValue.ofText("***"), ExampleValue.ofText("A")))),
                  SchemaConstraints.none()));
      SequencedMap<String, SchemaSpec> orderId = new LinkedHashMap<>();
      orderId.put("orderId", text);
      SequencedMap<String, SchemaSpec> found = new LinkedHashMap<>();
      found.put("id", text);
      ContractOperation readOrder = new ContractOperation(new OperationKey("GET /orders/{orderId}"),
            new OperationSpec(new RequestSpec(new ParameterSpecs(orderId), Optional.empty()),
                  new ResponseSpecs(List.of(json("200", object(found))))));
      ContractOperation read = new ContractOperation(new OperationKey("GET /payments/{id}"),
            new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()),
                  new ResponseSpecs(List.of(json("200", object(payment))))));
      ContractOperation pay = new ContractOperation(new OperationKey("POST /payments"),
            new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(object(order))),
                  new ResponseSpecs(List.of(json("201", object(paid))))));
      return new RestContract(ApiIdentity.of("Payments API", "1.0"), new ContractPaths(
            new ContractOperations(List.of(read, pay, readOrder)), new UnresolvedReferences(List.of())));
   }

   private static ResponseSpec json(String status, SchemaSpec schema) {
      return new ResponseSpec(status,
            Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(schema), DeclaredExamples.none()))));
   }

   private static SchemaSpec scalar(SchemaType type, NumericRange range) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(type, SchemaMembers.none()),
            new SchemaConstraints(range, Optional.empty()));
   }

   private static SchemaSpec constrained(SchemaType type, DeclaredValues declared, SchemaConstraints constraints) {
      return new SchemaSpec(declared, new SchemaStructure(type, SchemaMembers.none()), constraints);
   }

   private static SchemaSpec object(SequencedMap<String, SchemaSpec> properties) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(properties), Optional.empty())));
   }

   /** Each traced value of the candidate as its path and its origin. */
   private static List<String> origins(Example candidate) {
      return candidate.values().values().stream().map(value -> value.path().text() + " " + value.origin().source())
            .toList();
   }
}
