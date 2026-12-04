package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * The journeys a team's traffic correlates (E3.1, §14 H9): sessions by header
 * value, by trace id when the rule falls back, consecutive calls of one
 * operation one step, journeys by first operation, the sequence most sessions
 * follow proposed, the others listed, and the bounds on hostile traffic.
 */
class JourneyFinderTest {
   private static final CorrelationRule FALLBACK = new CorrelationRule(CorrelationHeader.of(""), TraceFallback.ON);
   private static final CorrelationRule HEADER_ONLY = new CorrelationRule(CorrelationHeader.of(""), TraceFallback.OFF);
   private static final List<String> PLACE_AND_PAY = List.of("POST /orders", "POST /orders/{id}/payments",
         "GET /orders/{id}");

   private final JourneyFinder finder = new JourneyFinder();
   private final List<CorrelatedCall> calls = new ArrayList<>();

   @Test
   void theCallsSharingAHeaderValueAreOneSessionWhateverTheirInterleaving() {
      sessions("h", 0, 3, PLACE_AND_PAY);

      Journeys journeys = finder.find(operations(), FALLBACK, calls);

      Journey journey = journeys.journeys().getFirst();
      assertEquals(List.of(PLACE_AND_PAY, 3, CorrelationSource.HEADER, false), List.of(names(journey.proposed()),
            journey.proposed().tally().sessions(), journey.proposed().tally().correlation(), journey.needsReview()));
      assertEquals(List.of(), journeys.omissions().omissions());
   }

   @Test
   void withoutHeaderTheTraceCorrelatesOnlyWhenTheRuleFallsBackAndTheJourneyNeedsReview() {
      sessions("t", 0, 2, List.of("POST /orders", "GET /orders/{id}"));

      Journey journey = finder.find(operations(), FALLBACK, calls).journeys().getFirst();
      assertTrue(journey.needsReview());
      assertEquals(2, journey.proposed().tally().sessions());

      Journeys refused = finder.find(operations(), HEADER_ONLY, calls);
      assertEquals(List.of(), refused.journeys());
      assertEquals(List.of(new WorkflowOmission("uncorrelated", 4)), refused.omissions().omissions());
   }

   @Test
   void oneHeaderSessionOfASequenceCorrelatesItByTheHeaderWhateverItsOrder() {
      sessions("t", 0, 1, PLACE_AND_PAY);
      sessions("h", 1, 1, PLACE_AND_PAY);
      sessions("t", 2, 1, PLACE_AND_PAY);

      Journey journey = finder.find(operations(), FALLBACK, calls).journeys().getFirst();
      assertEquals(List.of(new SessionTally(1, 2), 3, CorrelationSource.HEADER, false),
            List.of(journey.proposed().tally(), journey.proposed().tally().sessions(),
                  journey.proposed().tally().correlation(), journey.needsReview()));
   }

   @Test
   void theSequenceTheHeaderCorrelatesIsProposedBeforeOneMoreSessionsFollowByTheirTraceAlone() {
      sessions("t", 0, 3, PLACE_AND_PAY);
      sessions("h", 3, 1, List.of("POST /orders", "GET /orders/{id}"));
      sessions("t", 4, 1, List.of("POST /orders", "GET /orders/{id}"));

      Journey journey = finder.find(operations(), FALLBACK, calls).journeys().getFirst();

      assertEquals(List.of(List.of("POST /orders", "GET /orders/{id}"), new SessionTally(1, 1), false),
            List.of(names(journey.proposed()), journey.proposed().tally(), journey.needsReview()));
      assertEquals(List.of(new SessionTally(0, 3)),
            journey.variants().variants().stream().map(ObservedSequence::tally).toList());
   }

   @Test
   void withoutAnyHeaderSessionTheSequenceMostTracesFollowIsProposedAndNeedsReview() {
      sessions("t", 0, 1, List.of("POST /orders", "GET /orders/{id}"));
      sessions("t", 1, 2, PLACE_AND_PAY);

      Journey journey = finder.find(operations(), FALLBACK, calls).journeys().getFirst();

      assertEquals(List.of(PLACE_AND_PAY, new SessionTally(0, 2), CorrelationSource.TRACE, true),
            List.of(names(journey.proposed()), journey.proposed().tally(), journey.proposed().tally().correlation(),
                  journey.needsReview()));
   }

   @Test
   void theSequenceMostSessionsFollowIsProposedTheOthersListedMostSessionsFirstThenFirstObserved() {
      sessions("h", 0, 1, List.of("POST /orders", "GET /orders/{id}", "DELETE /orders/{id}"));
      sessions("h", 1, 1, List.of("POST /orders", "GET /orders/{id}"));
      sessions("h", 2, 3, PLACE_AND_PAY);
      sessions("h", 5, 2, List.of("POST /orders", "DELETE /orders/{id}"));

      Journey journey = finder.find(operations(), FALLBACK, calls).journeys().getFirst();

      assertEquals(PLACE_AND_PAY, names(journey.proposed()));
      assertEquals(
            List.of("POST /orders,DELETE /orders/{id}=2", "POST /orders,GET /orders/{id},DELETE /orders/{id}=1",
                  "POST /orders,GET /orders/{id}=1"),
            journey.variants().variants().stream()
                  .map(variant -> String.join(",", names(variant)) + "=" + variant.tally().sessions()).toList());
   }

   @Test
   void onATieTheFirstObservedSequenceIsProposed() {
      sessions("h", 0, 2, List.of("POST /orders", "GET /orders/{id}"));
      sessions("h", 2, 2, PLACE_AND_PAY);

      Journey journey = finder.find(operations(), FALLBACK, calls).journeys().getFirst();
      assertEquals(List.of("POST /orders", "GET /orders/{id}"), names(journey.proposed()));
   }

   @Test
   void sessionsStartingWithAnotherOperationAreAnotherJourneyInTheOrderObserved() {
      sessions("h", 0, 1, List.of("GET /orders/{id}", "DELETE /orders/{id}"));
      sessions("h", 1, 1, PLACE_AND_PAY);

      assertEquals(List.of("GET /orders/{id}", "POST /orders"), finder.find(operations(), FALLBACK, calls).journeys()
            .stream().map(journey -> journey.proposed().steps().first().value()).toList());
   }

   @Test
   void repeatedCallsOfOneOperationAreOneStepAndASessionOfOneStepIsNoJourney() {
      call("h", 1, "POST /orders");
      call("h", 1, "POST /orders");
      call("h", 1, "GET /orders/{id}");
      call("h", 1, "GET /orders/{id}");
      call("h", 1, "POST /orders");
      call("h", 2, "POST /orders");
      call("h", 2, "POST /orders");

      Journeys journeys = finder.find(operations(), FALLBACK, calls);
      assertEquals(List.of("POST /orders", "GET /orders/{id}", "POST /orders"),
            names(journeys.journeys().getFirst().proposed()));
      assertEquals(List.of(new WorkflowOmission("single", 1)), journeys.omissions().omissions());
   }

   @Test
   void aCallOfNoOperationOfTheContractIsSkippedAndAnUnreadableHeaderValueReadsAsAbsent() {
      call("h", 1, "POST /orders");
      calls.add(new CorrelatedCall(new CallTarget("GET", "/health"), marks(Optional.of("h-1"), Optional.empty())));
      calls.add(new CorrelatedCall(new CallTarget("GET", "/orders/A"),
            marks(Optional.of("x".repeat(257)), Optional.empty())));
      calls.add(new CorrelatedCall(new CallTarget("GET", "/orders/A"), marks(Optional.of("  "), Optional.empty())));
      call("h", 1, "GET /orders/{id}");

      Journeys journeys = finder.find(operations(), FALLBACK, calls);
      assertEquals(List.of("POST /orders", "GET /orders/{id}"), names(journeys.journeys().getFirst().proposed()));
      assertEquals(List.of(new WorkflowOmission("uncorrelated", 2)), journeys.omissions().omissions());
      assertTrue(new CallMarks(Optional.of("x".repeat(256)), Optional.empty()).header().isPresent());
   }

   @Test
   void atMostAThousandSessionsAndTheTenThousandMostRecentCallsAreRead() {
      IntStream.range(0, JourneyFinder.MOST_SESSIONS + 2).forEach(index -> call("h", index, "POST /orders"));
      call("h", 0, "GET /orders/{id}");
      call("h", JourneyFinder.MOST_SESSIONS + 1, "GET /orders/{id}");

      Journeys journeys = finder.find(operations(), FALLBACK, calls);
      assertEquals(1, journeys.journeys().getFirst().proposed().tally().sessions());
      assertEquals(Map.of("single", JourneyFinder.MOST_SESSIONS - 1, "session", 3), counts(journeys));

      calls.clear();
      call("h", 1, "GET /orders/{id}");
      IntStream.range(0, JourneyFinder.MOST_CALLS).forEach(index -> call("h", 1, "POST /orders"));
      assertEquals(List.of(new WorkflowOmission("call", 1), new WorkflowOmission("single", 1)),
            finder.find(operations(), FALLBACK, calls).omissions().omissions());
   }

   @Test
   void atMostTenVariantsAreListedTheOthersCounted() {
      IntStream.range(0, JourneyFinder.MOST_VARIANTS + 3).forEach(index -> {
         call("h", index, "POST /orders");
         IntStream.range(0, index + 1).forEach(step -> {
            call("h", index, "GET /orders/{id}");
            call("h", index, "DELETE /orders/{id}");
         });
      });

      Journeys journeys = finder.find(operations(), FALLBACK, calls);
      assertEquals(JourneyFinder.MOST_VARIANTS, journeys.journeys().getFirst().variants().variants().size());
      assertEquals(Map.of("variant", 2), counts(journeys));
   }

   @Test
   void aCorrelationHeaderIsAPlainLowerCaseNameTheStandardOneWhenBlank() {
      assertEquals("x-correlation-id", CorrelationHeader.of("  ").name());
      assertEquals("x-correlation-id", CorrelationHeader.of(null).name());
      assertEquals("x-request.id_2", CorrelationHeader.of(" X-Request.ID_2 ").name());
      assertEquals(64, CorrelationHeader.of("a".repeat(64)).name().length());
      assertThrows(CorrelationHeaderInvalid.class, () -> CorrelationHeader.of("a".repeat(65)));
      assertThrows(CorrelationHeaderInvalid.class, () -> CorrelationHeader.of("x correlation"));
      assertThrows(CorrelationHeaderInvalid.class, () -> new CorrelationHeader(null));
      assertEquals(List.of(TraceFallback.ON, TraceFallback.OFF),
            List.of(TraceFallback.of(true), TraceFallback.of(false)));
      assertFalse(new Journey(new ObservedSequence(new OperationSequence(List.of(new OperationKey("POST /orders"))),
            new SessionTally(1, 0)), new JourneyVariants(List.of())).needsReview());
   }

   /**
    * That many sessions numbered from {@code first}, their calls interleaved: by
    * header value ({@code h}) or by trace alone ({@code t}).
    */
   private void sessions(String kind, int first, int count, List<String> operations) {
      operations.forEach(
            operation -> IntStream.range(first, first + count).forEach(session -> call(kind, session, operation)));
   }

   private void call(String kind, int session, String operation) {
      String[] line = operation.split(" ", 2);
      Optional<String> header = Optional.of("journey-" + session).filter(value -> kind.equals("h"));
      Optional<String> trace = Optional.of("trace-" + session + "-" + calls.size())
            .map(value -> kind.equals("t") ? "trace-" + session : value);
      calls.add(new CorrelatedCall(new CallTarget(line[0], line[1].replace("{id}", "ORD-" + session)),
            marks(header, trace)));
   }

   private static CallMarks marks(Optional<String> header, Optional<String> trace) {
      return new CallMarks(header, trace);
   }

   private static List<String> names(ObservedSequence sequence) {
      return sequence.steps().operations().stream().map(OperationKey::value).toList();
   }

   private static Map<String, Integer> counts(Journeys journeys) {
      return journeys.omissions().omissions().stream()
            .collect(Collectors.toMap(WorkflowOmission::kind, WorkflowOmission::count));
   }

   private static WorkflowOperations operations() {
      return new WorkflowOperations(
            Stream.of("POST /orders", "POST /orders/{id}/payments", "GET /orders/{id}", "DELETE /orders/{id}")
                  .map(JourneyFinderTest::operation).toList());
   }

   private static WorkflowOperation operation(String key) {
      return new WorkflowOperation(new OperationKey(key),
            new OperationFacts(new OperationAddress(Optional.empty(), new DeclaredParameters(List.of())),
                  new OperationBehaviour(
                        new OperationAnswer(Optional.empty(),
                              new AnswerTerms(new EnumeratedFields(List.of()), new ContractLinks(List.of()))),
                        new NamedExamples(List.of()))));
   }
}
