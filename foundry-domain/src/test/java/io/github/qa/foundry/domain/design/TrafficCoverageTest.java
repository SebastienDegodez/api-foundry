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
import java.util.Set;
import java.util.function.Function;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * The coverage of a contract by its calls (E2.18) over the rules and bounds the
 * scenarios of contract-traffic-coverage.feature do not reach: a call whose
 * reading fails, the operations and names never listed, the bounds of each
 * list, the reading of a query.
 */
class TrafficCoverageTest {
   private static final NamingOrigin CONTRACT = new NamingOrigin(NamingSource.CONTRACT, "Order API 1.3");
   private static final SchemaSpec TEXT = new SchemaSpec(DeclaredValues.none(),
         new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()));

   @Test
   void aCallWhoseReadingFailsIsCountedAndTheOthersGoOn() {
      Function<ObservedPath, DecidedPattern> failing = path -> {
         if (path.segments().count() > 4) {
            throw new PathPatternInvalid(path.value());
         }
         return proposed("/orders/{orderId}/history");
      };

      CoverageReport report = measure(contract("GET /orders"), failing,
            Stream.of(bound("GET", "/orders/1/history/x", ""), bound("GET", "/orders/1/history", "")));

      assertEquals(List.of("GET /orders/{orderId}/history 1 proposed"), undocumented(report));
      assertEquals(Map.of(CoverageOmission.UNREAD_CALL, 1), report.omissions().made());
   }

   @Test
   void anOperationOpenApiDoesNotNameOrWhosePathReadsAsAValueIsNeverListed() {
      CoverageReport report = measure(contract("GET /orders"), path -> proposed(path.value()),
            Stream.of(bound("FETCH", "/orders/history", ""), bound("GET", "/keys/sk_live_abcdefgh", ""),
                  bound("GET", "/notes/" + "n".repeat(129), ""), bound("GET", "/notes/" + "n".repeat(128), "")));

      assertEquals(List.of("GET /notes/" + "n".repeat(128) + " 1 proposed"), undocumented(report));
      assertEquals(Map.of(CoverageOmission.WITHHELD_OPERATION, 3), report.omissions().made());
   }

   @Test
   void theCallsOfOneUndocumentedOperationAreCountedTogetherWithTheStatusOfItsPattern() {
      Function<ObservedPath, DecidedPattern> confirmed = path -> new DecidedPattern(
            PathPattern.parse("/orders/{orderId}/history", CONTRACT), PatternStatus.CONFIRMED);

      CoverageReport report = measure(contract("GET /orders"), confirmed,
            Stream.of(bound("GET", "/orders/1/history", ""), bound("get", "/orders/2/history", ""),
                  bound("DELETE", "/orders/2/history", "")));

      assertEquals(List.of("GET /orders/{orderId}/history 2 confirmed", "DELETE /orders/{orderId}/history 1 confirmed"),
            undocumented(report));
   }

   @Test
   void pastOneHundredOperationsNotObservedTheOthersAreCounted() {
      List<String> operations = IntStream.range(0, 103).mapToObj(index -> "GET /items" + word(index)).toList();

      CoverageReport report = measure(contract(operations.toArray(String[]::new)), path -> proposed("/"),
            Stream.of(bound("GET", "/items" + word(0), "")));

      List<OperationKey> unobserved = report.findings().operations().unobserved();
      assertEquals(List.of(100, "GET /items" + word(1), "GET /items" + word(100)),
            List.of(unobserved.size(), unobserved.getFirst().value(), unobserved.getLast().value()));
      assertEquals(Map.of(CoverageOmission.UNOBSERVED, 2), report.omissions().made());
   }

   @Test
   void exactlyOneHundredOperationsNotObservedAreAllListed() {
      CoverageReport report = measure(
            contract(IntStream.range(0, 100).mapToObj(index -> "GET /items" + word(index)).toArray(String[]::new)),
            path -> proposed("/"), Stream.of());

      assertEquals(100, report.findings().operations().unobserved().size());
      assertEquals(Map.of(), report.omissions().made());
   }

   @Test
   void pastOneHundredParametersTheirUsesAreCountedAKeptOneStillCounts() {
      String hundred = IntStream.range(0, 60).mapToObj(index -> "a" + word(index) + "=1")
            .reduce((first, second) -> first + "&" + second).orElseThrow();
      String more = IntStream.range(0, 50).mapToObj(index -> "b" + word(index) + "=1")
            .reduce((first, second) -> first + "&" + second).orElseThrow();

      CoverageReport report = measure(contract("GET /orders"), path -> proposed("/"),
            Stream.of(unbound("GET", "/orders", hundred), unbound("GET", "/orders", more + "&aaa=2")));

      List<UndocumentedParameter> parameters = report.findings().parameters();
      assertEquals(List.of(100, "aaa", new Presence(2, 2), "bbn"), List.of(parameters.size(),
            parameters.getFirst().key().name(), parameters.getFirst().presence(), parameters.getLast().key().name()));
      assertEquals(Map.of(CoverageOmission.PARAMETER, 10), report.omissions().made());
   }

   @Test
   void aDeclaredNameIsNotListedAndANameCarriedTwiceByOneCallCountsOnce() {
      CoverageReport report = measure(contract("GET /orders"), path -> proposed("/"),
            Stream.of(unbound("GET", "/orders", "status=PAID&size=1&size=2&"), unbound("GET", "/orders", "")));

      assertEquals(List.of("GET /orders size 1/2"), parameters(report));
   }

   @Test
   void aNameInBracketsIsTheNameOfItsParameter() {
      CoverageReport report = measure(contract("GET /orders"), path -> proposed("/"), Stream
            .of(unbound("GET", "/orders", "status[in]=PAID&filter%5Bkind%5D=a&filter[since]=b&ids[]=1&ids[]=2&[x]=1")));

      assertEquals(List.of("GET /orders filter 1/1", "GET /orders ids 1/1"), parameters(report));
      assertEquals(Map.of(CoverageOmission.WITHHELD_PARAMETER, 1), report.omissions().made());
   }

   @Test
   void aNameInBracketsTheOperationDeclaresAsWrittenIsDeclared() {
      SequencedMap<String, SchemaSpec> declared = new LinkedHashMap<>();
      declared.put("filter[status]", TEXT);
      RestContract contract = new RestContract(ApiIdentity.of("Order API", "1.3"),
            new ContractPaths(
                  new ContractOperations(List.of(new ContractOperation(new OperationKey("GET /orders"),
                        new OperationSpec(new RequestSpec(new ParameterSpecs(declared), Optional.empty()),
                              new ResponseSpecs(List.of(new ResponseSpec("200", Optional.empty()))))))),
                  new UnresolvedReferences(List.of())));

      CoverageReport report = measure(contract, path -> proposed("/"),
            Stream.of(unbound("GET", "/orders", "filter[status]=PAID"), unbound("GET", "/orders", "filter[kind]=a")));

      assertEquals(List.of("GET /orders filter 1/2"), parameters(report));
   }

   @Test
   void aCredentialATooLongNameFreeTextOrANameThatReadsAsAValueIsWithheld() {
      CoverageReport report = measure(contract("GET /orders"), path -> proposed("/"),
            Stream.of(unbound("GET", "/orders", "API_KEY=1&" + "n".repeat(65) + "=1&" + "n".repeat(64)
                  + "=1&2024-01-31=1&" + "x".repeat(385) + "%41=1&Jean%20Dupont=1&sk_live_abcdefghijkl=1")));

      assertEquals(List.of("GET /orders " + "n".repeat(64) + " 1/1"), parameters(report));
      assertEquals(Map.of(CoverageOmission.WITHHELD_PARAMETER, 6), report.omissions().made());
   }

   @Test
   void anUnboundCallThatMatchesNothingIsNotThisApis() {
      CoverageReport report = measure(contract("GET /orders"), path -> proposed("/baskets"),
            Stream.of(unbound("GET", "/baskets", "")));

      assertEquals(List.of(), undocumented(report));
      assertEquals(List.of(new OperationKey("GET /orders")), report.findings().operations().unobserved());
   }

   @Test
   void aPathKeptFixedMatchesOnlyAnExactTemplate() {
      PathDecisions decisions = new PathDecisions(List.of(new PathCorrection(
            PathPattern.parse("/orders/{orderId}", CONTRACT), PathPattern.parse("/orders/history", CONTRACT))));
      CoverageReport report = new TrafficCoverage(contract("GET /orders/{orderId}"),
            new CoverageReading(new PathReading(decisions, path -> proposed("/orders/history")),
                  new HiddenParameters(Set.of())))
            .measure(new CoverageCalls(List.of(bound("GET", "/orders/history", ""))));

      assertEquals(List.of("GET /orders/history 1 proposed"), undocumented(report));
   }

   @Test
   void aQueryIsReadForItsFirstSixtyFourNamesTheOthersCountedValuesNeverRead() {
      String query = IntStream.range(0, 70).mapToObj(index -> "q" + word(index) + "=v%ZZ")
            .reduce((first, second) -> first + "&" + second).orElseThrow() + "&qaa=again&=empty&&q%20b+c";

      QueryNames names = QueryNames.of(query);

      assertEquals(List.of(64, "qaa", "qcl", 7),
            List.of(names.names().size(), names.names().getFirst(), names.names().getLast(), names.unread()));
      assertEquals(List.of("a", "b c", "%zz", "d"), QueryNames.of("a&b+c=1&%zz&d=&a=2").names());
      assertEquals(List.of(), QueryNames.of("").names());
      assertEquals(List.of("a"), QueryNames.of("&a").names());
      assertEquals(List.of("a"), QueryNames.of("=x&a").names());
      assertEquals(List.of("x".repeat(381) + "A"), QueryNames.of("x".repeat(381) + "%41=1").names());
   }

   @Test
   void optionsAndAHeadWhereGetMatchesAreCountedNeverListedAndTheCallsOfTheApiAreCounted() {
      CoverageReport report = measure(contract("GET /orders", "GET /orders/{orderId}"), path -> proposed("/items"),
            Stream.of(bound("OPTIONS", "/anywhere", ""), unbound("OPTIONS", "/orders", ""),
                  unbound("options", "/x", ""), bound("head", "/orders/1", ""), bound("HEAD", "/items", ""),
                  unbound("HEAD", "/x", ""), bound("GET", "/orders", "")));

      assertEquals(List.of("HEAD /items 1 proposed"), undocumented(report));
      assertEquals(Map.of(CoverageOmission.IMPLICIT_CALL, 3), report.omissions().made());
      assertEquals(List.of(5, List.of(new OperationKey("GET /orders/{orderId}"))),
            List.of(report.calls(), report.findings().operations().unobserved()));
   }

   @Test
   void anApiNoCallCountedForHasNoCall() {
      assertEquals(0,
            measure(contract("GET /orders"), path -> proposed("/x"), Stream.of(unbound("GET", "/baskets", "")))
                  .calls());
   }

   @Test
   void theStatusMostCallsOfAnUndocumentedOperationGotIsProposedAnUnreadableOneNever() {
      CoverageReport report = measure(contract("GET /orders"), path -> proposed("/orders/{orderId}/history"),
            Stream.of(answered("/orders/1/history", "404"), answered("/orders/2/history", "201"),
                  answered("/orders/3/history", "201"), answered("/orders/4/history", "404"),
                  answered("/orders/5/history", "abc"), answered("/orders/6/history", "600"),
                  answered("/orders/7/history", "600"), answered("/orders/8/history", "600")));

      UndocumentedOperation history = report.findings().operations().undocumented().getFirst();
      assertEquals(List.of(8, Optional.of("404")), List.of(history.calls(), history.statuses().mostFrequent()));
   }

   @Test
   void statusesAreReadOnlyFromOneHundredToFiveHundredNinetyNineAndAtMostSixteenKept() {
      ObservedStatuses statuses = IntStream.range(0, 20)
            .mapToObj(index -> ObservedStatuses.of(String.valueOf(200 + index))).reduce(ObservedStatuses::plus)
            .orElseThrow().plus(ObservedStatuses.of("219")).plus(ObservedStatuses.of("215"));

      assertEquals(List.of(22, 16, Optional.of("215")),
            List.of(statuses.calls(), statuses.counts().size(), statuses.mostFrequent()));
      assertEquals(
            List.of(Optional.of("100"), Optional.of("599"), Optional.empty(), Optional.empty(), Optional.empty(),
                  Optional.empty(), Optional.empty(), Optional.empty()),
            Stream.of("100", "599", "099", "60", "2000", "2x0", "20x", "/00").map(ObservedStatuses::of)
                  .map(ObservedStatuses::mostFrequent).toList());
   }

   @Test
   void anUndocumentedOperationWhoseParameterNameIsTooLongIsNeverListed() {
      CoverageReport report = measure(contract("GET /orders"), path -> proposed("/orders/{" + "n".repeat(128) + "}"),
            Stream.of(bound("GET", "/orders/1", "")));

      assertEquals(List.of(), undocumented(report));
      assertEquals(Map.of(CoverageOmission.WITHHELD_OPERATION, 1), report.omissions().made());
   }

   private static CoverageReport measure(RestContract contract, Function<ObservedPath, DecidedPattern> patterns,
         Stream<CoverageCall> calls) {
      return new TrafficCoverage(contract, new CoverageReading(new PathReading(new PathDecisions(List.of()), patterns),
            new HiddenParameters(Set.of("api_key")))).measure(new CoverageCalls(calls.toList()));
   }

   private static List<String> undocumented(CoverageReport report) {
      return report.findings().operations().undocumented().stream()
            .map(operation -> operation.operation().operation().key() + " " + operation.calls() + " "
                  + operation.operation().status().name().toLowerCase(java.util.Locale.ROOT))
            .toList();
   }

   private static List<String> parameters(CoverageReport report) {
      return report
            .findings().parameters().stream().map(parameter -> parameter.key().operation().value() + " "
                  + parameter.key().name() + " " + parameter.presence().present() + "/" + parameter.presence().of())
            .toList();
   }

   private static DecidedPattern proposed(String pattern) {
      return new DecidedPattern(PathPattern.parse(pattern, CONTRACT), PatternStatus.PROPOSED);
   }

   private static CoverageCall bound(String method, String path, String query) {
      return new CoverageCall(call(method, path, query), CallAttachment.BOUND);
   }

   private static CoverageCall unbound(String method, String path, String query) {
      return new CoverageCall(call(method, path, query), CallAttachment.UNBOUND);
   }

   private static ObservedCall call(String method, String path, String query) {
      return call(method, path, query, "200");
   }

   private static ObservedCall call(String method, String path, String query, String status) {
      return new ObservedCall(
            new ObservedRequest(new CallTarget(method, path), new ObservedInput(query, Optional.empty())),
            new ObservedResponse(status, Optional.empty()));
   }

   private static CoverageCall answered(String path, String status) {
      return new CoverageCall(call("GET", path, "", status), CallAttachment.BOUND);
   }

   private static RestContract contract(String... operations) {
      List<ContractOperation> declared = new ArrayList<>();
      for (String operation : operations) {
         SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
         parameters.put("status", TEXT);
         declared.add(new ContractOperation(new OperationKey(operation),
               new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()),
                     new ResponseSpecs(List.of(new ResponseSpec("200", Optional.empty()))))));
      }
      return new RestContract(ApiIdentity.of("Order API", "1.3"),
            new ContractPaths(new ContractOperations(declared), new UnresolvedReferences(List.of())));
   }

   /** A word of letters only: {@code aa}, {@code ab}… */
   private static String word(int index) {
      return "" + (char) ('a' + index / 26) + (char) ('a' + index % 26);
   }
}
