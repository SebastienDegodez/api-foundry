package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.time.Instant;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * {@code path.naming v2} and the decisions of a person (E2.8, E2.12, PRD §8):
 * the technical cases the acceptance criteria do not decide one by one (which
 * segment is variable, the singular, the ranks, the shape a correction keeps),
 * swept here.
 */
class PathNamingV2Test {
   private static final MediaType JSON = new MediaType("application/json");
   private static final NamingDictionaries NO_DICTIONARY = new NamingDictionaries(List.of());

   @ParameterizedTest(name = "{0} → {1}")
   @CsvSource({"/carts/7f3a, /carts/{cartId}", "/orders/C-1042, /orders/{orderId}",
         "/categories/12, /categories/{categoryId}", "/addresses/9, /addresses/{addressId}", "/boxes/3, /boxes/{boxId}",
         "/branches/4, /branches/{branchId}", "/wishes/5, /wishes/{wishId}", "/status/6, /status/{statusId}",
         "/analysis/7, /analysis/{analysisId}", "/glass/8, /glass/{glassId}",
         "/order-lines/12, /order-lines/{orderLineId}", "/order_lines/12, /order_lines/{orderLineId}",
         "/api/v1/carts/7f3a, /api/v1/carts/{cartId}", "/v2.1/items/42, /v2.1/items/{itemId}", "/42, /{id}",
         "/v1/42, /v1/{id}", "/carts/7f3a/9b2c, /carts/{cartId}/{cartId2}",
         "/carts/7f3a/items/42, /carts/{cartId}/items/{itemId}", "/orders/history, /orders/history",
         "/orders/, /orders/", "/s/1, /s/{sId}"})
   void withoutContractOrDictionaryAVariableSegmentIsNamedAfterTheWordBeforeIt(String path, String pattern) {
      assertEquals(pattern, single(naming(), path).decided().pattern().text());
   }

   @Test
   void aWordThatTakesThreeDistinctValuesAtOnePlaceIsAValueOfThePattern() {
      List<PathPatternGroup> groups = groups(naming(), List.of(), "/users/alice/profile", "/users/bob/profile",
            "/users/carol/profile", "/users/alice/profile", "/orders/history", "/orders/summary", "/orders/export");

      assertEquals(List.of("/users/{userId}/profile", "/orders/history", "/orders/summary", "/orders/export"),
            groups.stream().map(group -> group.decided().pattern().text()).toList());
      assertEquals(4, groups.getFirst().calls());
   }

   @ParameterizedTest(name = "{0}")
   @ValueSource(strings = {"/users/1 /orders/2 /carts/3", "/v1/users/42 /v1/orders/7 /v1/carts/9",
         "/api/users/search /api/orders/search /api/carts/search", "/users /orders /carts"})
   void aWordIsAValueOnlyRightAfterACollectionNeverACollectionOfItsOwn(String paths) {
      List<PathPatternGroup> groups = groups(naming(), List.of(), paths.split(" "));

      assertEquals(3, groups.size(),
            "apart: " + groups.stream().map(group -> group.decided().pattern().text()).toList());
   }

   @Test
   void twoDistinctWordsAtOnePlaceStayFixedSegments() {
      List<PathPatternGroup> groups = groups(naming(), List.of(), "/api/orders/list", "/api/carts/list");

      assertEquals(List.of("/api/orders/list", "/api/carts/list"),
            groups.stream().map(group -> group.decided().pattern().text()).toList());
   }

   @Test
   void eachNameSaysWhereItComesFrom() {
      List<NamedSegment> named = single(naming(), "/carts/7f3a/42").decided().pattern().namedSegments();

      assertEquals(new NamingOrigin(NamingSource.PREVIOUS_SEGMENT, "carts"), named.get(0).origin());
      assertEquals(new NamingOrigin(NamingSource.PREVIOUS_SEGMENT, "carts"), named.get(1).origin());
      assertEquals(new NamingOrigin(NamingSource.PREVIOUS_SEGMENT, ""),
            single(naming(), "/42").decided().pattern().namedSegments().getFirst().origin());
   }

   @Test
   void aContractTemplateThatFitsNamesThePathExactTemplatesFirst() {
      PathNamingV2 naming = naming(contract("Order API", "GET /orders/{orderId}", "GET /orders/v2",
            "DELETE /orders/{id}/lines/{line}", "GET /orders/{orderId}/lines/{lineId}", "GET /orders/{a"));

      List<PathPatternGroup> groups = groups(naming, List.of(), "/orders/C-1042", "/orders/v2", "/orders/7/lines/8",
            "/orders/C-1099");

      assertEquals(List.of("/orders/{orderId}", "/orders/v2", "/orders/{id}/lines/{line}"),
            groups.stream().map(group -> group.decided().pattern().text()).toList());
      assertEquals(List.of(2, 1, 1), groups.stream().map(PathPatternGroup::calls).toList());
      assertEquals(new NamingOrigin(NamingSource.CONTRACT, "Order API 1.3"),
            groups.getFirst().decided().pattern().namedSegments().getFirst().origin());
      assertEquals(List.of("/orders/C-1042"), groups.getFirst().observed(1));
      assertEquals(List.of("/orders/C-1042", "/orders/C-1099"), groups.getFirst().observed(3));
   }

   @Test
   void theFirstDictionaryHoldingOneValueOfAPlaceNamesIt() {
      NamingDictionaries dictionaries = new NamingDictionaries(List.of(dictionary("generic.csv", "param", "C-2077"),
            dictionary("bad.csv", "customer id", "C-2077"), dictionary("customers.csv", "customerId", "C 2077"),
            dictionary("clients.csv", "clientKey", "C 2077")));
      PathNamingV2 naming = new PathNamingV2(ContractPathTemplates.of(List.of()), dictionaries);

      PathPattern pattern = single(naming, "/clients/C-1042", "/clients/C%202077").decided().pattern();

      assertEquals("/clients/{customerId}", pattern.text());
      assertEquals(new NamingOrigin(NamingSource.DICTIONARY, "customers.csv"),
            pattern.namedSegments().getFirst().origin());
   }

   @ParameterizedTest(name = "{0}")
   @ValueSource(strings = {"orders/{orderId}", "/orders/{orderId", "/orders/orderId}", "/orders/{}", "/orders/{1st}",
         "/orders/{id}/lines/{id}", "/orders/{or der}"})
   void aTextThatIsNotAPathPatternIsRefused(String text) {
      PathPatternInvalid refused = assertThrows(PathPatternInvalid.class,
            () -> PathPattern.parse(text, NamingOrigin.person()));
      assertEquals(text, refused.text());
   }

   @ParameterizedTest(name = "{0} → {1}")
   @CsvSource({"/orders/{orderId}, /orders/history, true", "/orders/{orderId}, /orders/{id}, true",
         "/orders/{orderId}, /commandes/{orderId}, false", "/orders/{orderId}, /orders/{orderId}/x, false",
         "/orders/history, /orders/{orderId}, false", "/orders/{orderId}, /orders/{param1}, false",
         "/orders/{orderId}, /orders/{P}, false", "/orders/{orderId}, /orders/{argument12}, false",
         "/orders/{orderId}, /orders/{parameterized}, true", "/orders/{orderId}, /orders, false"})
   void aCorrectionKeepsTheShapeOfTheProposedPatternAndNamesNothingGenerically(String proposed, String corrected,
         boolean accepted) {
      PathPattern from = PathPattern.parse(proposed, NamingOrigin.person());
      PathPattern to = PathPattern.parse(corrected, NamingOrigin.person());

      Optional<PathCorrectionInvalid> refusal = refusal(from, to);

      assertEquals(accepted, refusal.isEmpty());
      refusal.ifPresent(
            refused -> assertEquals(List.of(proposed, corrected), List.of(refused.proposed(), refused.corrected())));
   }

   @Test
   void theDecisionsApplyInTheOrderTakenEachToWhatTheEarlierOnesGave() {
      PathPattern carts = pattern("/carts/{cartId}");
      PathPattern baskets = pattern("/carts/{basketId}");
      List<PathDecision> decisions = List.of(new PathConfirmation(carts), new PathCorrection(carts, baskets),
            new PathCorrection(carts, pattern("/carts/{bagId}")), new PathCorrection(baskets, pattern("/carts/2024")),
            new PathCorrection(baskets, pattern("/carts/{trolleyId}")), new PathConfirmation(baskets));

      List<PathPatternGroup> groups = groups(naming(), decisions, "/carts/7f3a", "/carts/2024", "/carts/9b2c");

      assertEquals(List.of("/carts/{trolleyId} CORRECTED 2", "/carts/2024 CORRECTED 1"),
            groups.stream().map(PathNamingV2Test::described).toList());
   }

   @Test
   void aConfirmationKeepsTheProposedPatternAndConfirmsOnlyIt() {
      List<PathDecision> decisions = List.of(new PathConfirmation(pattern("/carts/{cartId}")),
            new PathConfirmation(pattern("/orders/{orderId}")));

      assertEquals(List.of("/carts/{cartId} CONFIRMED 1", "/items/{itemId} PROPOSED 1"),
            groups(naming(), decisions, "/carts/7f3a", "/items/3").stream().map(PathNamingV2Test::described).toList());
   }

   @Test
   void aRevertedRenameStaysRevertedWhateverIsDecidedAfter() {
      List<PathDecision> decisions = List.of(new PathCorrection(pattern("/carts/{cartId}"), pattern("/carts/{a}")),
            new PathCorrection(pattern("/carts/{a}"), pattern("/carts/{cartId}")),
            new PathCorrection(pattern("/carts/{cartId}"), pattern("/carts/{cartId}")),
            new PathConfirmation(pattern("/orders/{orderId}")));

      assertEquals("/carts/{cartId} CORRECTED 1", described(single(naming(), decisions, "/carts/7f3a")));
   }

   @ParameterizedTest(name = "{0} kept fixed: {1}")
   @CsvSource({"/orders/history, true", "/orders/C-1042, false", "/orders/recent, false"})
   void aPathAPersonKeptFixedMatchesOnlyAnExactOperation(String path, boolean fixed) {
      PathDecisions decisions = new PathDecisions(List.of(new PathConfirmation(pattern("/orders/recent")),
            new PathCorrection(pattern("/orders/{orderId}"), pattern("/orders/history")),
            new PathCorrection(pattern("/orders/{orderId}"), pattern("/orders/{id}"))));
      ObservedCall call = new ObservedCall(
            new ObservedRequest(new CallTarget("GET", path), new ObservedInput("", Optional.empty())),
            new ObservedResponse("200", Optional.of(new ObservedBody("{}", JSON))));

      assertEquals(fixed, decisions.keepsFixed(new ObservedPath(path)));
      assertEquals(fixed ? List.of() : List.of("GET /orders/{orderId}"),
            new ObservedCalls(List.of(call)).casesFor(contract("Order API", "GET /orders/{orderId}"), decisions)
                  .candidates().stream().map(example -> example.operation().value()).toList());
   }

   @Test
   void aDecisionIsStampedWithItsDecider() {
      Instant now = Instant.parse("2026-12-03T15:00:00Z");
      PathPatternDecided decided = new PathPatternDecided(new PathConfirmation(pattern("/carts/{cartId}")),
            new PathDecisionStamp(new Decider("karim"), now));

      assertEquals("karim", decided.stamp().decider().name());
      assertThrows(IllegalArgumentException.class, () -> new Decider(" "));
      assertEquals("path.naming v2", PathNamingV2.REFERENCE.text());
   }

   private static String described(PathPatternGroup group) {
      return group.decided().pattern().text() + " " + group.decided().status() + " " + group.calls();
   }

   private static Optional<PathCorrectionInvalid> refusal(PathPattern from, PathPattern to) {
      try {
         new PathCorrection(from, to);
         return Optional.empty();
      } catch (PathCorrectionInvalid refused) {
         return Optional.of(refused);
      }
   }

   @Test
   void eachPathTakesThePatternOfItsGroupEachDistinctPathDecidedOnce() {
      ObservedPaths paths = new ObservedPaths(
            List.of(new ObservedPath("/orders/O-1"), new ObservedPath("/orders/O-2"), new ObservedPath("/orders/O-1")));
      PathDecisions decisions = new PathDecisions(List.of(new PathConfirmation(pattern("/orders/{orderId}"))));

      java.util.function.Function<ObservedPath, DecidedPattern> decided = paths.decided(naming(), decisions);

      assertEquals("/orders/{orderId} CONFIRMED", decided.apply(new ObservedPath("/orders/O-1")).pattern().text() + " "
            + decided.apply(new ObservedPath("/orders/O-1")).status());
      assertEquals(decided.apply(new ObservedPath("/orders/O-2")), decided.apply(new ObservedPath("/orders/O-1")));
      assertEquals(paths.grouped(naming(), decisions).getFirst().decided(),
            decided.apply(new ObservedPath("/orders/O-2")));
   }

   private static PathPattern pattern(String text) {
      return PathPattern.parse(text, NamingOrigin.person());
   }

   private static PathNamingV2 naming(RestContract... contracts) {
      return new PathNamingV2(ContractPathTemplates.of(List.of(contracts)), NO_DICTIONARY);
   }

   private static PathPatternGroup single(PathNamingV2 naming, String... paths) {
      return single(naming, List.of(), paths);
   }

   private static PathPatternGroup single(PathNamingV2 naming, List<PathDecision> decisions, String... paths) {
      List<PathPatternGroup> groups = groups(naming, decisions, paths);
      assertEquals(1, groups.size(), groups.toString());
      assertTrue(groups.getFirst().decided().pattern().namedSegments().stream()
            .noneMatch(segment -> segment.name().generic()));
      return groups.getFirst();
   }

   private static List<PathPatternGroup> groups(PathNamingV2 naming, List<PathDecision> decisions, String... paths) {
      return new ObservedPaths(Arrays.stream(paths).map(ObservedPath::new).toList()).grouped(naming,
            new PathDecisions(decisions));
   }

   private static NamingDictionary dictionary(String name, String field, String value) {
      return new NamingDictionary(name, new DictionaryEntries(field, List.of(value)));
   }

   private static RestContract contract(String api, String... operations) {
      SchemaSpec object = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("object"), SchemaMembers.none()));
      return new RestContract(ApiIdentity.of(api, "1.3"), new ContractPaths(
            new ContractOperations(Arrays.stream(operations)
                  .map(key -> new ContractOperation(new OperationKey(key),
                        new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.empty()),
                              new ResponseSpecs(List.of(new ResponseSpec("200",
                                    Optional.of(new DeclaredContent(JSON,
                                          new BodySpec(Optional.of(object), DeclaredExamples.none())))))))))
                  .toList()),
            new UnresolvedReferences(List.of())));
   }
}
