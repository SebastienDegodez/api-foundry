package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotEquals;

import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.stream.Stream;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;
import org.junit.jupiter.api.Test;

/**
 * The ids of the workflows of one request (E3.3): a journey's starts with
 * {@code traffic-}, which no scenario or lifecycle takes, so no two workflows
 * share a file; a long name is cut before its rank, never the rank itself.
 */
class WorkflowIdsTest {
   @Test
   void aScenarioNeverTakesTheIdOfAJourney() {
      WorkflowIds ids = new WorkflowIds(Set.of(), "workflow");

      WorkflowId journey = ids.journey("createOrder");
      WorkflowId scenario = new WorkflowIds(Set.of(), "workflow").next("Traffic createOrder");

      assertEquals(List.of("traffic-createorder", "traffic_createorder"), List.of(journey.value(), scenario.value()));
      assertNotEquals(journey, scenario);
   }

   @Test
   void aScenarioThatWouldBeNamedLikeAJourneyStaysApartWithinOneRequestToo() {
      WorkflowIds ids = new WorkflowIds(Set.of(), "workflow");

      assertEquals(List.of("traffic-createorder", "traffic_createorder", "createorder-journey"),
            Stream.of(ids.journey("createOrder"), ids.next("traffic-createOrder"), ids.next("createOrder journey"))
                  .map(WorkflowId::value).toList());
   }

   @ParameterizedTest
   @ValueSource(ints = {57, 63, 64})
   void aLongOperationIdIsCutBeforeThePrefixAndTheRankAreKept(int length) {
      String operationId = "createOrder" + "X".repeat(length - "createOrder".length());
      WorkflowIds ids = new WorkflowIds(Set.of(), "workflow");

      String first = ids.journey(operationId).value();
      String second = ids.journey(operationId).value();

      String kept = operationId.toLowerCase(Locale.ROOT);
      assertEquals(List.of("traffic-" + kept.substring(0, 56), "traffic-" + kept.substring(0, 54) + "-2"),
            List.of(first, second));
      assertEquals(List.of(64, 64), List.of(first.length(), second.length()));
   }

   @Test
   void aCutNeverEndsOnAHyphen() {
      WorkflowIds ids = new WorkflowIds(Set.of(), "workflow");

      assertEquals("traffic-" + "a".repeat(55), ids.journey("a".repeat(55) + "-b").value());
   }

   @Test
   void aNameWithoutLettersTakesTheUnnamedNameAndATakenIdItsRank() {
      WorkflowIds ids = new WorkflowIds(Set.of("lifecycle"), "lifecycle");

      assertEquals(List.of("lifecycle-2", "traffic-lifecycle"),
            List.of(ids.next("!!").value(), ids.journey("é").value()));
   }
}
