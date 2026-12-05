package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import java.util.regex.Pattern;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The links deduced from the {@code Location} header the traffic shows (E3.4):
 * the target its path names among the {@code GET} operations, each parameter
 * fed by the top-level member of the body that holds the identifier, the
 * expression most calls agree on, and the bounds on hostile traffic.
 */
class LocationLinksTest {
   private static final String CREATED = "{\"id\":\"ORD-104233\",\"status\":\"CREATED\"}";

   private final LocationLinks deduction = new LocationLinks();

   @Test
   void theCreationsOfAnOrderLeadToItsReadingThroughTheMemberThatHoldsItsIdentifier() {
      DeducedLinks deduced = deduction.deduce(orders("getOrder"),
            Stream.generate(() -> creation("/orders/ORD-104233", CREATED)).limit(18).toList());

      assertEquals(List.of("POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/id 18 location"),
            described(deduced));
   }

   @Test
   void aNumberIsHeldByANumberAndTheMemberMustBeAPlainNameThatReadsAsNoValue() {
      assertEquals(List.of("POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/orderId 1 location"),
            described(deduction.deduce(orders("getOrder"),
                  List.of(creation("/orders/42", "{\"o id\":42,\"C-1042\":42,\"total\":420,\"orderId\":42}")))));
      assertEquals(List.of(), described(deduction.deduce(orders("getOrder"),
            List.of(creation("/orders/4.2", "{\"id\":4.2}"), creation("/orders/A", "{\"id\":\"B\"}")))));
   }

   @Test
   void theExpressionMostCallsAgreeOnWinsTheFirstOnATie() {
      List<LocationCall> tie = List.of(creation("/orders/A", "{\"id\":\"A\"}"),
            creation("/orders/B", "{\"ref\":\"B\"}"));
      List<LocationCall> most = Stream.concat(tie.stream(), Stream.of(creation("/orders/C", "{\"ref\":\"C\"}")))
            .toList();

      assertEquals(List.of("POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/id 2 location"),
            described(deduction.deduce(orders("getOrder"), tie)));
      assertEquals(List.of("POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/ref 3 location"),
            described(deduction.deduce(orders("getOrder"), most)));
   }

   @Test
   void onlyTheCallsWhoseBodyHoldsTheIdentifierAreCounted() {
      List<LocationCall> calls = List.of(creation("/orders/A", "{\"id\":\"A\"}"), creation("/orders/B", "{}"),
            creation("/orders/C", "not json"), creation("/orders/D", "{\"id\":\"D\"}"));

      assertEquals(List.of("POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/id 2 location"),
            described(deduction.deduce(orders("getOrder"), calls)));
   }

   @Test
   void onlyACallOfTheContractWhoseLocationNamesAnotherReadingLeadsSomewhere() {
      List<LocationCall> calls = List.of(
            new LocationCall(new CallTarget("POST", "/carts"), answer("/orders/A", "{\"id\":\"A\"}")),
            new LocationCall(new CallTarget("GET", "/orders/A"), answer("/orders/A", "{\"id\":\"A\"}")),
            creation("/orders/A/payments", "{\"id\":\"A\"}"), creation("/unknown/A", "{\"id\":\"A\"}"),
            creation("orders/A", "{\"id\":\"A\"}"));

      assertEquals(List.of(), described(deduction.deduce(orders("getOrder"), calls)));
   }

   @Test
   void aTargetWithoutAPlainOperationIdIsNamedByItsOperationOnly() {
      assertEquals(List.of("POST /orders → GET /orders/{orderId}  orderId=$response.body#/id 1 location"),
            described(deduction.deduce(orders("get order!"), List.of(creation("/orders/ORD-104233", CREATED)))));
   }

   @Test
   void aBodyTooLongOrBrokenFeedsNothingAndOnlyTheFirstThousandCallsAreRead() {
      String padded = "{\"id\":\"A\",\"pad\":\"" + "x".repeat(LocationLinks.LONGEST_BODY) + "\"}";
      assertEquals(List.of(), described(deduction.deduce(orders("getOrder"),
            List.of(creation("/orders/A", padded), creation("/orders/A", "{\"id\":\"A")))));
      String fits = "{\"id\":\"A\",\"pad\":\"" + "x".repeat(LocationLinks.LONGEST_BODY - 19) + "\"}";
      assertEquals(LocationLinks.LONGEST_BODY, fits.length());
      assertEquals(1, deduction.deduce(orders("getOrder"), List.of(creation("/orders/A", fits))).links().size());

      List<LocationCall> calls = Stream
            .concat(
                  IntStream.range(0, LocationLinks.MOST_CALLS)
                        .mapToObj(index -> creation("/orders/A", "{\"id\":\"A\"}")),
                  Stream.of(creation("/orders/B", "{\"ref\":\"B\"}"), creation("/orders/B", "{\"ref\":\"B\"}")))
            .toList();
      assertEquals(List.of("POST /orders → GET /orders/{orderId} getOrder orderId=$response.body#/id 1000 location"),
            described(deduction.deduce(orders("getOrder"), calls)));
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', nullValues = "none", value = {"/orders/A|/orders/A",
         "  /orders/A?page=2#top  |/orders/A", "/orders/A#top|/orders/A",
         "https://api.example.com/orders/A?x=1|/orders/A", "https://api.example.com|/", "https://api.example.com?x=1|/",
         "HTTP://h:8080/a|/a", "http://[::1]:8080/orders/A|/orders/A", "https://[2001:db8::7]/orders/A|/orders/A",
         "//api.example.com/orders/A|/orders/A", "//[::1]/orders/A?x=1|/orders/A", "http://[::1|none", "orders/A|none",
         "mailto:claire@example.com|none", "1http://h/a|none", "|none"})
   void theLocationNamesThePathOfAPathOrOfAnAbsoluteUrl(String location, String path) {
      assertEquals(Optional.ofNullable(path), LocationLinks.path(location == null ? "" : location));
   }

   @Test
   void aLocationLongerThanTwoThousandAndFortyEightCharactersNamesNoPath() {
      String longest = "/" + "a".repeat(LocationLinks.LONGEST_LOCATION - 1);

      assertEquals(Optional.of(longest), LocationLinks.path(longest));
      assertEquals(Optional.empty(), LocationLinks.path(longest + "a"));
   }

   private static List<String> described(DeducedLinks deduced) {
      return deduced.links().stream().map(LocationLinksTest::described).toList();
   }

   private static String described(DeducedLink deduced) {
      ContractLink link = deduced.link().link().link();
      return deduced.link().operation().value() + " → " + link.target().operation().orElseThrow().value() + " "
            + link.target().identifier().orElse("") + " "
            + String.join(",",
                  link.parameters().stream().map(parameter -> parameter.name() + "=" + parameter.expression()).toList())
            + " " + deduced.calls() + " " + deduced.link().link().origin().code();
   }

   private static LocationCall creation(String location, String body) {
      return new LocationCall(new CallTarget("POST", "/orders"), answer(location, body));
   }

   private static LocatedAnswer answer(String location, String body) {
      return new LocatedAnswer(location, body);
   }

   private static WorkflowOperations orders(String readingId) {
      return new WorkflowOperations(List.of(operation("POST /orders", "createOrder"),
            operation("POST /orders/{orderId}/payments", "payOrder"), operation("GET /orders/{orderId}", readingId)));
   }

   private static WorkflowOperation operation(String key, String identifier) {
      List<DeclaredParameter> parameters = Pattern.compile("\\{([^}]+)}").matcher(key).results()
            .map(match -> new DeclaredParameter(match.group(1), ParameterPlace.PATH)).toList();
      return new WorkflowOperation(new OperationKey(key),
            new OperationFacts(new OperationAddress(Optional.of(identifier), new DeclaredParameters(parameters)),
                  new OperationBehaviour(
                        new OperationAnswer(Optional.of(new SuccessStatus(200)),
                              new AnswerTerms(new EnumeratedFields(List.of()), new ContractLinks(List.of()))),
                        new NamedExamples(List.of()))));
   }
}
