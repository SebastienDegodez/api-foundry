package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * The OpenAPI 3.1 document consolidated from the calls of a flow (E2.4) and
 * {@code schema.inference v1} (PRD §8), over the rules and bounds the scenarios
 * do not cover. The document is read one line per scalar.
 */
class TrafficConsolidationTest {
   private static final NamingOrigin PERSON = new NamingOrigin(NamingSource.PERSON, "karim");
   private static final MediaType JSON = new MediaType("application/json");
   private static final String POST = "paths > /orders > post > ";
   private static final String REQUEST = POST + "requestBody > content > application/json > schema > ";

   private final TrafficConsolidation consolidation = new TrafficConsolidation("orders-svc",
         new HiddenParameters(Set.of("API_KEY")));

   @Test
   void theDocumentNamesItsFlowAndItsAlgorithms() {
      DocumentMapping document = consolidation.consolidate(List.of()).document();

      assertEquals(List.of("openapi: 3.1.0", "info > title: orders-svc", "info > version: 0.1.0",
            "info > description: Consolidated by Foundry from observed traffic (schema.inference v1, path.naming v1).",
            "paths: {}"), FlatDocument.lines(document));
   }

   @Test
   void aPropertyInEveryObjectIsRequiredAnotherOptionalWithTheirCounts() {
      ConsolidatedDocument consolidated = consolidation.consolidate(List.of(post("{\"customer\":{\"id\":1}}"),
            post("{\"customer\":{\"id\":2,\"email\":\"e\"}}"), post("{\"customer\":null}")));

      assertEquals(List.of("request customer 3/3 object 2, null 1", "request customer.id 2/2 integer 2",
            "request customer.email 1/2 string 1"), fields(consolidated));
      assertEquals(
            List.of("type: object", "properties > customer > type[0]: object", "properties > customer > type[1]: null",
                  "properties > customer > properties > id > type: integer",
                  "properties > customer > properties > email > type: string",
                  "properties > customer > required[0]: id", "required[0]: customer"),
            FlatDocument.under(consolidated.document(), REQUEST));
   }

   @Test
   void integersAndNumbersTogetherAreNumbersAnIntegerAloneStaysAnInteger() {
      ConsolidatedDocument consolidated = consolidation
            .consolidate(List.of(post("{\"a\":1,\"b\":2}"), post("{\"a\":1.5,\"b\":3}")));

      assertEquals(List.of("request a 2/2 number 2", "request b 2/2 integer 2"), fields(consolidated));
   }

   @Test
   void aConflictIsFlaggedNeverDecidedWhatItHoldsUnread() {
      ConsolidatedDocument consolidated = consolidation.consolidate(
            List.of(post("{\"a\":{\"x\":1}}"), post("{\"a\":\"t\"}"), post("{\"a\":\"u\"}"), post("{\"a\":null}")));

      assertEquals(List.of("request a 4/4 string 2, object 1, null 1 conflict"), fields(consolidated));
      assertEquals(
            List.of("x-foundry-type-conflict[0] > type: string", "x-foundry-type-conflict[0] > count: 2",
                  "x-foundry-type-conflict[1] > type: object", "x-foundry-type-conflict[1] > count: 1"),
            FlatDocument.under(consolidated.document(), REQUEST + "properties > a > "));
   }

   @Test
   void aBodyOfTwoTypesIsAConflictListedAtItsRoot() {
      ConsolidatedDocument consolidated = consolidation.consolidate(List.of(post("{\"a\":1}"), post("[1]")));

      assertEquals(List.of("request  2/2 object 1, array 1 conflict"), fields(consolidated));
   }

   @Test
   void theElementsOfEveryArrayAreOnePlaceListedWhenTheyConflict() {
      ConsolidatedDocument consolidated = consolidation
            .consolidate(List.of(post("{\"lines\":[{\"sku\":\"A\"},{\"sku\":\"B\",\"qty\":1}],\"tags\":[1,\"x\"]}"),
                  post("{\"lines\":[],\"tags\":[]}")));

      assertEquals(List.of("request lines 2/2 array 2", "request lines[].sku 2/2 string 2",
            "request lines[].qty 1/2 integer 1", "request tags 2/2 array 2",
            "request tags[] 2/2 string 1, integer 1 conflict"), fields(consolidated));
      assertEquals(
            List.of("type: array", "items > type: object", "items > properties > sku > type: string",
                  "items > properties > qty > type: integer", "items > required[0]: sku"),
            FlatDocument.under(consolidated.document(), REQUEST + "properties > lines > "));
   }

   @Test
   void aMaskedValueIsAPresenceNeverAType() {
      ConsolidatedDocument consolidated = consolidation
            .consolidate(List.of(post("{\"a\":\"***\",\"b\":\"REDACTED\"}"), post("{\"a\":2}")));

      assertEquals(List.of("request a 2/2 integer 1", "request b 1/2 "), fields(consolidated));
      assertEquals(List.of("properties > a > type: integer", "properties > b: {}", "required[0]: a"),
            FlatDocument.under(consolidated.document(), REQUEST).stream().skip(1).toList());
   }

   @Test
   void onlyNullGivesTheNullType() {
      ConsolidatedDocument consolidated = consolidation.consolidate(List.of(post("{\"a\":null}")));

      assertEquals(List.of("properties > a > type: null"), FlatDocument.under(consolidated.document(), REQUEST).stream()
            .filter(line -> line.contains("> a >")).toList());
   }

   @Test
   void anUnreadableBodyIsNotReadItsCallStillCounted() {
      ConsolidatedDocument consolidated = consolidation
            .consolidate(List.of(post("{\"a\":1}"), post("{\"a\":"), post("{\"a\":1e99999999999}")));

      assertEquals(3, consolidated.report().operations().getFirst().count());
      assertEquals(List.of("request a 2/2 number 2"), fields(consolidated));
   }

   @Test
   void theResponseBodiesOfEachStatusAreOnePlace() {
      ConsolidatedDocument consolidated = consolidation
            .consolidate(List.of(post("1", "{\"id\":\"O-1\"}"), post("2", "{\"id\":7,\"ok\":true}")));

      assertEquals(List.of("response 201 id 2/2 string 1, integer 1 conflict", "response 201 ok 1/2 boolean 1"),
            consolidated.report().operations().getFirst().fields().stream().map(TrafficConsolidationTest::field)
                  .toList());
   }

   @Test
   void aBodyThatIsNotJsonIsAString() {
      PatternedCall call = call("POST", "/orders", PatternStatus.CONFIRMED, "/orders", "",
            Optional.of(new ObservedBody("<order/>", new MediaType("application/xml; charset=utf-8"))), "201",
            Optional.empty());

      DocumentMapping document = consolidation.consolidate(List.of(call)).document();

      assertEquals(
            List.of("requestBody > required: true", "requestBody > content > application/xml > schema > type: string",
                  "responses > 201 > description: Observed in 1 call"),
            FlatDocument.under(document, POST).stream().skip(1).toList());
   }

   @Test
   void aMediaTypeThatIsNotOneIsAnOctetStream() {
      List<String> types = Stream.of("text/<b>", "json", "a/" + "b".repeat(126), "", "Application/JSON")
            .map(type -> call("POST", "/orders", PatternStatus.CONFIRMED, "/orders", "",
                  Optional.of(new ObservedBody("1", new MediaType(type))), "201", Optional.empty()))
            .map(call -> consolidation.consolidate(List.of(call)).document())
            .map(document -> FlatDocument.under(document, POST + "requestBody > content > ").getFirst()).toList();

      assertEquals(List.of("application/octet-stream > schema > type: string",
            "application/octet-stream > schema > type: integer", "application/octet-stream > schema > type: string",
            "application/octet-stream > schema > type: string", "application/json > schema > type: integer"), types);
   }

   @Test
   void theRequestBodyIsRequiredOnlyWhenEveryCallCarriesOne() {
      DocumentMapping document = consolidation.consolidate(List.of(post("{}", "{}"),
            call("POST", "/orders", PatternStatus.CORRECTED, "/orders", "", Optional.empty(), "400", Optional.empty())))
            .document();

      assertEquals(List.of("description: Observed in 2 calls", "requestBody > required: false",
            "requestBody > content > application/json > schema > type: object",
            "responses > 201 > description: Observed in 1 call",
            "responses > 201 > content > application/json > schema > type: object",
            "responses > 400 > description: Observed in 1 call"), FlatDocument.under(document, POST));
   }

   @Test
   void atMostTenStatusesInTheOrderTheyCame() {
      List<PatternedCall> calls = IntStream.range(0, 11).mapToObj(index -> call("GET", "/orders",
            PatternStatus.CONFIRMED, "/orders", "", Optional.empty(), String.valueOf(200 + index), Optional.empty()))
            .toList();

      List<String> statuses = FlatDocument.under(consolidation.consolidate(calls).document(),
            "paths > /orders > get > responses > ");

      assertEquals(
            IntStream.range(0, 10).mapToObj(index -> (200 + index) + " > description: Observed in 1 call").toList(),
            statuses);
   }

   @Test
   void eachQueryParameterIsAStringRequiredWhenEveryCallCarriesItNeverACredential() {
      List<PatternedCall> calls = List.of(get("/orders/1", "page=1&api_key=k&X-Amz-Signature=s&q=a"),
            get("/orders/2", "page=2&=x&" + "n".repeat(QueryTally.LONGEST_NAME + 1) + "=1&"
                  + "m".repeat(QueryTally.LONGEST_NAME) + "=1"));

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);
      String parameters = "paths > /orders/{orderId} > get > parameters";

      assertEquals(List.of("[0] > name: orderId", "[0] > in: path", "[0] > required: true",
            "[0] > schema > type: string", "[1] > name: page", "[1] > in: query", "[1] > required: true",
            "[1] > schema > type: string", "[2] > name: q", "[2] > in: query", "[2] > required: false",
            "[2] > schema > type: string", "[3] > name: " + "m".repeat(QueryTally.LONGEST_NAME), "[3] > in: query",
            "[3] > required: false", "[3] > schema > type: string"),
            FlatDocument.under(consolidated.document(), parameters));
      assertEquals(List.of("query page 2/2 string 2", "query q 1/2 string 1",
            "query " + "m".repeat(QueryTally.LONGEST_NAME) + " 1/2 string 1"), fields(consolidated));
   }

   @Test
   void atMostFiftyQueryNamesPerOperation() {
      String query = String.join("&",
            IntStream.range(0, QueryTally.NAMES + 1).mapToObj(index -> "p" + index + "=1").toList());

      ConsolidatedDocument consolidated = consolidation
            .consolidate(List.of(get("/orders/1", query), get("/orders/2", "p0=1&p50=1")));

      assertEquals(QueryTally.NAMES, fields(consolidated).size());
      assertEquals("query p0 2/2 string 2", fields(consolidated).getFirst());
   }

   @Test
   void aPatternStillProposedIsToConfirmAndLeftOutOfTheDocument() {
      ConsolidatedDocument consolidated = consolidation.consolidate(List.of(
            call("GET", "/orders/{id}", PatternStatus.PROPOSED, "/orders/1", "", Optional.empty(), "200",
                  Optional.empty()),
            post("{}"),
            call("get", "/orders/{id}", PatternStatus.PROPOSED, "/orders/2", "", Optional.empty(), "200",
                  Optional.empty()),
            call("DELETE", "/orders", PatternStatus.PROPOSED, "/orders", "", Optional.empty(), "204",
                  Optional.empty())));

      assertEquals(
            List.of(new PatternToConfirm(new TrafficOperation("GET", pattern("/orders/{id}")), 2),
                  new PatternToConfirm(new TrafficOperation("DELETE", pattern("/orders")), 1)),
            consolidated.report().pending().toConfirm());
      assertEquals(List.of("paths > /orders > post > description: Observed in 1 call"),
            FlatDocument.under(consolidated.document(), "").stream().filter(line -> line.startsWith("paths"))
                  .filter(line -> line.endsWith("post > description: Observed in 1 call")).toList());
   }

   @Test
   void theMethodsOfOnePathAreOnePathItemInTheOrderTheyCame() {
      ConsolidatedDocument consolidated = consolidation.consolidate(List.of(get("/orders/1", ""), call("delete",
            "/orders/{orderId}", PatternStatus.CONFIRMED, "/orders/1", "", Optional.empty(), "204", Optional.empty())));

      assertEquals(List.of("get", "delete"), FlatDocument.under(consolidated.document(), "paths > /orders/{orderId} > ")
            .stream().map(line -> line.split(" > ")[0]).distinct().toList());
      assertEquals(List.of("GET /orders/{orderId} 1", "DELETE /orders/{orderId} 1"),
            consolidated.report().operations().stream().map(operation -> operation.operation().method() + " "
                  + operation.operation().pattern().text() + " " + operation.count()).toList());
   }

   @Test
   void atMostAHundredOperationsTheCallsOfTheOthersAndOfUnknownMethodsLeftOut() {
      List<PatternedCall> calls = new ArrayList<>();
      calls.add(call("FETCH", "/x", PatternStatus.CONFIRMED, "/x", "", Optional.empty(), "200", Optional.empty()));
      IntStream.range(0, TrafficConsolidation.OPERATIONS + 1).forEach(index -> {
         calls.add(call("GET", "/p" + index, PatternStatus.CONFIRMED, "/p" + index, "", Optional.empty(), "200",
               Optional.empty()));
         calls.add(call("GET", "/p" + index, PatternStatus.CONFIRMED, "/p" + index, "", Optional.empty(), "200",
               Optional.empty()));
      });

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);

      assertEquals(TrafficConsolidation.OPERATIONS, consolidated.report().operations().size());
      assertEquals("/p99", consolidated.report().operations().getLast().operation().pattern().text());
      assertEquals(3, consolidated.report().pending().leftOut());
   }

   @Test
   void atMostAThousandBodiesPerPlace() {
      List<PatternedCall> calls = IntStream.range(0, SchemaInferenceV1.BODIES + 1).mapToObj(index -> post("{\"a\":1}"))
            .toList();

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);

      assertEquals(List.of("request a 1000/1000 integer 1000"), fields(consolidated));
      assertEquals(1001, consolidated.report().operations().getFirst().count());
   }

   @Test
   void theSameCallsGiveTheSameDocument() {
      List<PatternedCall> calls = List.of(post("{\"b\":1,\"a\":{\"z\":true,\"y\":[1]}}"), get("/orders/1", "x=1"));

      assertEquals(consolidation.consolidate(calls), consolidation.consolidate(calls));
      assertEquals(FlatDocument.lines(consolidation.consolidate(calls).document()),
            FlatDocument.lines(consolidation.consolidate(calls).document()));
   }

   @Test
   void noObservedValueReachesTheDocument() {
      DocumentMapping document = consolidation.consolidate(
            List.of(call("POST", "/orders", PatternStatus.CONFIRMED, "/orders", "api_key=AKIA&lang=fr-secret",
                  Optional.of(new ObservedBody("{\"password\":\"Sup3r\",\"n\":12.5}", JSON)), "201",
                  Optional.of(new ObservedBody("{\"id\":\"O-7\"}", JSON)))))
            .document();

      String text = String.join("\n", FlatDocument.lines(document));
      List.of("AKIA", "Sup3r", "12.5", "O-7", "fr-secret", "api_key")
            .forEach(value -> assertFalse(text.contains(value), value + " in " + text));
      assertTrue(text.contains("password > type: string"), text);
   }

   /** The fields of the query and of the request bodies, the responses aside. */
   static List<String> fields(ConsolidatedDocument consolidated) {
      return consolidated.report().operations().stream().flatMap(operation -> operation.fields().stream())
            .map(TrafficConsolidationTest::field).filter(field -> !field.startsWith("response")).toList();
   }

   private static String field(InferredField field) {
      Presence presence = field.observation().presence();
      KindShares shares = field.observation().shares();
      return field.at().place() + " " + field.at().path() + " " + presence.present() + "/" + presence.of() + " "
            + String.join(", ",
                  shares.shares().stream().map(share -> share.kind().type() + " " + share.count()).toList())
            + (shares.conflict() ? " conflict" : "");
   }

   private static PatternedCall post(String body) {
      return post(body, "{\"id\":\"O-1\"}");
   }

   private static PatternedCall post(String body, String response) {
      return call("POST", "/orders", PatternStatus.CONFIRMED, "/orders", "", Optional.of(new ObservedBody(body, JSON)),
            "201", Optional.of(new ObservedBody(response, JSON)));
   }

   private static PatternedCall get(String path, String query) {
      return call("GET", "/orders/{orderId}", PatternStatus.CONFIRMED, path, query, Optional.empty(), "200",
            Optional.empty());
   }

   static PatternedCall call(String method, String pattern, PatternStatus status, String path, String query,
         Optional<ObservedBody> request, String responseStatus, Optional<ObservedBody> response) {
      return new PatternedCall(new DecidedPattern(pattern(pattern), status),
            new ObservedCall(new ObservedRequest(new CallTarget(method, path), new ObservedInput(query, request)),
                  new ObservedResponse(responseStatus, response)));
   }

   private static PathPattern pattern(String text) {
      return PathPattern.parse(text, PERSON);
   }
}
