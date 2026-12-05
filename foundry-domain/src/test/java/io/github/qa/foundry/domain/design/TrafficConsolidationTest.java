package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;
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
            "info > description: Consolidated by Foundry from observed traffic (schema.inference v1, path.naming v2).",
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
   void aMaskedValueBesideNullGivesNoType() {
      ConsolidatedDocument consolidated = consolidation
            .consolidate(List.of(post("{\"a\":null}"), post("{\"a\":\"***\"}")));

      assertEquals(List.of("properties > a: {}"), FlatDocument.under(consolidated.document(), REQUEST).stream()
            .filter(line -> line.startsWith("properties > a")).toList());
      assertEquals(List.of("request a 2/2 null 1"), fields(consolidated));
   }

   @Test
   void membersKeyedByValuesAreOneSchemaTheirNamesNeverWritten() {
      ConsolidatedDocument consolidated = consolidation.consolidate(List.of(
            post("{\"owner\":\"o\",\"keys\":{\"AKIAIOSFODNN7EXAMPLE\":{\"active\":true},"
                  + "\"lea.durand@example.com\":{\"active\":false,\"since\":\"x\"}}}"),
            post("{\"owner\":\"p\",\"keys\":{\"2024-01-31\":{\"active\":true},\"C-1042\":{\"active\":true},"
                  + "\"123e4567-e89b-12d3-a456-426614174000\":{\"active\":true}}}")));

      List<String> keys = FlatDocument.under(consolidated.document(), REQUEST + "properties > keys > ");
      assertEquals(List.of("type: object", "additionalProperties > type: object",
            "additionalProperties > properties > active > type: boolean",
            "additionalProperties > properties > since > type: string", "additionalProperties > required[0]: active"),
            keys);
      assertEquals(List.of("request owner 2/2 string 2", "request keys 2/2 object 2", "request keys.* 5/5 object 5",
            "request keys.*.active 5/5 boolean 5", "request keys.*.since 1/5 string 1"), fields(consolidated));
      assertEquals(Map.of(Omission.NAME, 5), consolidated.report().omissions().made());
      String text = String.join("\n", FlatDocument.lines(consolidated.document()));
      List.of("AKIA", "durand", "2024", "1042", "123e4567").forEach(name -> assertFalse(text.contains(name), name));
   }

   @Test
   void aLargeObjectSeenOnceKeepsItsNamesAsProperties() {
      ConsolidatedDocument consolidated = consolidation.consolidate(List.of(post(
            "{\"profile\":{" + IntStream.range(0, 25).mapToObj(slot -> "\"field" + (char) ('a' + slot) + "\":" + slot)
                  .collect(java.util.stream.Collectors.joining(",")) + "}}")));

      assertEquals(26, fields(consolidated).size());
      assertEquals(0, consolidated.report().omissions().count(Omission.NAME));
   }

   @Test
   void manyNamesRarelySeenAgainAreAMapMergedIntoOneSchema() {
      List<PatternedCall> calls = IntStream.range(0, 8)
            .mapToObj(index -> post(
                  "{\"stock\":{" + IntStream.range(0, 4).mapToObj(slot -> "\"" + name(index * 4 + slot) + "\":" + slot)
                        .collect(java.util.stream.Collectors.joining(",")) + "}}"))
            .toList();

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);

      assertEquals(List.of("type: object", "additionalProperties > type: integer"),
            FlatDocument.under(consolidated.document(), REQUEST + "properties > stock > "));
      assertEquals(List.of("request stock 8/8 object 8", "request stock.* 32/32 integer 32"), fields(consolidated));
      assertEquals(32, consolidated.report().omissions().count(Omission.NAME));
      assertEquals(List.of(true, false),
            consolidated.report().operations().stream().flatMap(operation -> operation.fields().stream())
                  .filter(field -> field.at().place().equals("request")).map(InferredField::required).toList());
   }

   @Test
   void theMembersOfAMapAreMergedNestedObjectsAndArraysIncluded() {
      List<PatternedCall> calls = IntStream.range(0, 8)
            .mapToObj(index -> post("{\"stock\":{"
                  + IntStream.range(0, 4)
                        .mapToObj(slot -> "\"" + name(index * 4 + slot) + "\":{\"pack\":{\"w\":" + slot
                              + "},\"tags\":[{\"t\":\"x\"}]}")
                        .collect(java.util.stream.Collectors.joining(","))
                  + "}}"))
            .toList();

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);

      assertEquals(
            List.of("type: object", "additionalProperties > type: object",
                  "additionalProperties > properties > pack > type: object",
                  "additionalProperties > properties > pack > properties > w > type: integer",
                  "additionalProperties > properties > pack > required[0]: w",
                  "additionalProperties > properties > tags > type: array",
                  "additionalProperties > properties > tags > items > type: object",
                  "additionalProperties > properties > tags > items > properties > t > type: string",
                  "additionalProperties > properties > tags > items > required[0]: t",
                  "additionalProperties > required[0]: pack", "additionalProperties > required[1]: tags"),
            FlatDocument.under(consolidated.document(), REQUEST + "properties > stock > "));
   }

   @Test
   void namesHiddenUnderAHiddenNameOrInAnArrayAreCountedToo() {
      ConsolidatedDocument consolidated = consolidation
            .consolidate(List.of(post("{\"AKIAIOSFODNN7EXAMPLE\":{\"2024-01-31\":1},\"list\":[{\"a@b.co\":1}]}")));

      assertEquals(Map.of(Omission.NAME, 3), consolidated.report().omissions().made());
      assertTrue(FlatDocument.under(consolidated.document(), POST).stream()
            .noneMatch(line -> line.startsWith("parameters")));
   }

   @Test
   void eachOmissionHasTheCodeTheScreenReads() {
      assertEquals(List.of("body", "unreadable", "field", "status", "name", "query-name"),
            Stream.of(Omission.values()).map(Omission::code).toList());
   }

   @Test
   void theBodiesPastTheCharactersOfAnOperationAreCountedUnread() {
      String large = "{\"a\":\"" + "x".repeat(900 * 1024) + "\"}";

      ConsolidatedDocument consolidated = consolidation.consolidate(List.of(post(large), post(large), post(large)));

      assertEquals(List.of("request a 2/2 string 2"), fields(consolidated));
      assertEquals(Map.of(Omission.BODY, 1), consolidated.report().omissions().made());
   }

   @Test
   void inAMapTheNamesOfHalfItsObjectsStayPropertiesTheOthersAreMerged() {
      List<PatternedCall> calls = IntStream
            .range(0,
                  8)
            .mapToObj(
                  index -> post(
                        "{\"stock\":{\"total\":\"t\","
                              + IntStream.range(0, 4).mapToObj(slot -> "\"" + name(index * 4 + slot) + "\":" + slot)
                                    .collect(java.util.stream.Collectors.joining(","))
                              + (index < 4 ? ",\"unit\":\"u\"" : "") + "}}"))
            .toList();

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);

      assertEquals(
            List.of("type: object", "properties > total > type: string", "properties > unit > type: string",
                  "required[0]: total", "additionalProperties > type: integer"),
            FlatDocument.under(consolidated.document(), REQUEST + "properties > stock > "));
      assertEquals(List.of("request stock 8/8 object 8", "request stock.total 8/8 string 8",
            "request stock.unit 4/8 string 4", "request stock.* 32/32 integer 32"), fields(consolidated));
      assertEquals(32, consolidated.report().omissions().count(Omission.NAME));
   }

   @Test
   void theVariantsOfAUnionAreAllPropertiesEachSeenInAFewObjects() {
      List<PatternedCall> calls = IntStream.range(0, 10)
            .mapToObj(index -> post("{\"id\":\"e\",\"type\":\"t\"," + "\"created\":\"c\",\"source\":\"s\","
                  + IntStream.range(0, 4).mapToObj(slot -> "\"" + name((index % 5) * 4 + slot) + "\":" + slot)
                        .collect(java.util.stream.Collectors.joining(","))
                  + "}"))
            .toList();

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);

      assertEquals(24, fields(consolidated).size());
      assertTrue(fields(consolidated).contains("request aa 2/10 integer 2"), fields(consolidated).toString());
      assertEquals(Map.of(), consolidated.report().omissions().made());
   }

   @Test
   void theFieldsOfAPartialUpdateAreAllPropertiesEachSetByAFewCalls() {
      List<PatternedCall> calls = IntStream.range(0, 24)
            .mapToObj(index -> post("{"
                  + IntStream.of(index, index + 7, index + 13).mapToObj(slot -> "\"" + name(slot % 24) + "\":" + slot)
                        .collect(java.util.stream.Collectors.joining(","))
                  + "}"))
            .toList();

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);

      assertEquals(24, fields(consolidated).size());
      assertTrue(fields(consolidated).stream().allMatch(field -> field.contains(" 3/24 ")),
            fields(consolidated).toString());
      assertEquals(Map.of(), consolidated.report().omissions().made());
   }

   @Test
   void manyNamesSeenInMostObjectsAreProperties() {
      String object = "{\"stock\":{" + IntStream.range(0, MemberTallies.MAP_NAMES)
            .mapToObj(slot -> "\"" + name(slot) + "\":1").collect(java.util.stream.Collectors.joining(",")) + "}}";

      ConsolidatedDocument consolidated = consolidation.consolidate(List.of(post(object), post(object)));

      assertEquals(MemberTallies.MAP_NAMES + 1, fields(consolidated).size());
      assertEquals(Map.of(), consolidated.report().omissions().made());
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
      assertEquals(Map.of(Omission.UNREADABLE, 1), consolidated.report().omissions().made());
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
                  "responses > 201 > description: Observed response"),
            FlatDocument.under(document, POST));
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

      assertEquals(
            List.of("requestBody > required: false", "requestBody > content > application/json > schema > type: object",
                  "responses > 201 > description: Observed response",
                  "responses > 201 > content > application/json > schema > type: object",
                  "responses > 400 > description: Observed response"),
            FlatDocument.under(document, POST));
   }

   @Test
   void atMostTenStatusesInTheOrderTheyCameTheCallsOfTheOthersCounted() {
      List<PatternedCall> calls = IntStream.range(0, 13)
            .mapToObj(index -> call("GET", "/orders", PatternStatus.CONFIRMED, "/orders", "", Optional.empty(),
                  String.valueOf(200 + Math.min(index, 11)), Optional.empty()))
            .toList();

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);
      List<String> statuses = FlatDocument.under(consolidated.document(), "paths > /orders > get > responses > ");

      assertEquals(
            IntStream.range(0, 10).mapToObj(index -> (200 + index) + " > description: Observed response").toList(),
            statuses);
      assertEquals(Map.of(Omission.STATUS, 3), consolidated.report().omissions().made());
   }

   @Test
   void eachQueryParameterIsAStringRequiredWhenEveryCallCarriesItNeverACredential() {
      List<PatternedCall> calls = List.of(get("/orders/1", "page=1&api_key=k&API_KEY=s&q=a&sk_live_abc&C-1042=1"),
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
      assertEquals(Map.of(Omission.QUERY_NAME, 3), consolidated.report().omissions().made());
      assertFalse(FlatDocument.lines(consolidated.document()).stream()
            .anyMatch(line -> line.contains("sk_live") || line.contains("1042")));
   }

   @Test
   void atMostFiftyQueryNamesPerOperation() {
      String query = String.join("&",
            IntStream.range(0, QueryTally.NAMES + 1).mapToObj(index -> name(index) + "=1").toList());

      ConsolidatedDocument consolidated = consolidation
            .consolidate(List.of(get("/orders/1", query), get("/orders/2", "aa=1&" + name(QueryTally.NAMES) + "=1")));

      assertEquals(QueryTally.NAMES, fields(consolidated).size());
      assertEquals("query aa 2/2 string 2", fields(consolidated).getFirst());
      assertEquals(2, consolidated.report().omissions().count(Omission.QUERY_NAME));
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
      assertEquals(List.of("/orders"), FlatDocument.under(consolidated.document(), "paths > ").stream()
            .map(line -> line.split(" > ")[0]).distinct().toList());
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
   void atMostTwoHundredBodiesPerPlaceTheOthersCounted() {
      List<PatternedCall> calls = IntStream.range(0, SchemaInferenceV1.BODIES + 1).mapToObj(index -> post("{\"a\":1}"))
            .toList();

      ConsolidatedDocument consolidated = consolidation.consolidate(calls);

      assertEquals(List.of("request a 200/200 integer 200"), fields(consolidated));
      assertEquals(201, consolidated.report().operations().getFirst().count());
      assertEquals(Map.of(Omission.BODY, 2), consolidated.report().omissions().made());
   }

   @Test
   void theSameCallsGiveTheSameDocument() {
      List<PatternedCall> calls = List.of(post("{\"b\":1,\"a\":{\"z\":true,\"y\":[1]}}"), get("/orders/1", "x=1"));

      assertEquals(consolidation.consolidate(calls).document(), consolidation.consolidate(calls).document());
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
   /** {@code aa}, {@code ab}… a name of letters only. */
   private static String name(int index) {
      return "" + (char) ('a' + index / 26) + (char) ('a' + index % 26);
   }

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
