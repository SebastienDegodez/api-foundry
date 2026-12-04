package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.LifecycleContracts.STATUS;
import static io.github.qa.foundry.domain.design.LifecycleContracts.operation;
import static io.github.qa.foundry.domain.design.LifecycleContracts.transition;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.ArrayList;
import java.util.List;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The paths of a lifecycle (E3.5): from each start, the described transitions
 * followed in order without visiting a state twice, and the bounds of the
 * search.
 */
class LifecyclePathsTest {
   private static final WorkflowOperation CHANGE = operation("POST /orders/{orderId}/events", "change", List.of(STATUS),
         List.of());

   @Test
   void eachPathFollowsTheTransitionsInOrderWithoutVisitingAStateTwice() {
      LifecyclePaths paths = paths(List.of("PENDING", "PAID"), described("PENDING", "PAID"),
            described("PAID", "SHIPPED"), described("PAID", "PENDING"), described("PENDING", "CANCELLED"),
            described("SHIPPED", "PAID"));

      assertEquals(List.of(List.of("PENDING", "PAID", "SHIPPED"), List.of("PENDING", "CANCELLED"),
            List.of("PAID", "SHIPPED"), List.of("PAID", "PENDING", "CANCELLED")), states(paths));
      assertEquals(new WorkflowOmission("path", 0), paths.omission());
   }

   @Test
   void aStartNoTransitionLeavesGivesNoPath() {
      LifecyclePaths paths = paths(List.of("SHIPPED"), described("PENDING", "PAID"));

      assertEquals(List.of(), paths.paths());
      assertEquals(new WorkflowOmission("path", 0), paths.omission());
   }

   @Test
   void atMostTwentyPaths() {
      assertEquals(new WorkflowOmission("path", 0), fan(20).omission());
      LifecyclePaths paths = fan(21);
      assertEquals(PathSearch.MOST_PATHS, paths.paths().size());
      assertEquals(new WorkflowOmission("path", 1), paths.omission());
   }

   @Test
   void atMostNineteenTransitionsAPath() {
      assertEquals(new WorkflowOmission("path", 0), chain(19).omission());
      LifecyclePaths paths = chain(20);
      assertEquals(List.of(PathSearch.MOST_TRANSITIONS),
            paths.paths().stream().map(path -> path.transitions().size()).toList());
      assertEquals(new WorkflowOmission("path", 1), paths.omission());
   }

   @Test
   void atMostOneThousandTransitionsTriedALifecycle() {
      List<DescribedTransition> complete = new ArrayList<>();
      IntStream.range(0, 40).forEach(from -> IntStream.range(0, 40).filter(to -> to != from)
            .forEach(to -> complete.add(described("S" + from, "S" + to))));

      LifecyclePaths paths = paths(List.of("S0"), complete.toArray(DescribedTransition[]::new));

      assertTrue(paths.paths().size() <= PathSearch.MOST_PATHS);
      assertEquals(new WorkflowOmission("path", 1), paths.omission());
   }

   @Test
   void aPathKnowsItsStatesItsStepsAndTheirTexts() {
      LifecyclePath path = LifecyclePath.from(new LifecycleStart("PENDING", CHANGE)).then(described("PENDING", "PAID"));

      assertTrue(path.moves());
      assertFalse(LifecyclePath.from(new LifecycleStart("PENDING", CHANGE)).moves());
      assertTrue(path.visits("PENDING"));
      assertFalse(path.visits("SHIPPED"));
      assertEquals("PAID", path.end());
      assertEquals(List.of("PENDING", "PENDING → PAID"), path.texts());
      assertEquals(List.of("PENDING", "PAID"),
            path.steps(new StateField(STATUS)).stream().map(step -> step.captures().get("status")).toList());
   }

   @Test
   void aSearchBudgetRefusesPastItsStepsAndSaysSo() {
      SearchBudget budget = new SearchBudget(2);
      assertTrue(budget.spend());
      assertTrue(budget.spend());
      assertFalse(budget.exhausted());
      assertFalse(budget.spend());
      assertTrue(budget.exhausted());
      assertFalse(budget.spend());
   }

   @Test
   void theFirstTransitionOfEachPairOfStatesAndTheFirstStartOfEachStateWin() {
      WorkflowOperation other = operation("POST /orders/{orderId}/other", "other", List.of(STATUS), List.of());
      DescribedTransitions transitions = new DescribedTransitions(
            List.of(described("PENDING", "PAID"), new DescribedTransition(transition("PENDING", "PAID"), other)));
      LifecycleStarts starts = new LifecycleStarts(
            List.of(new LifecycleStart("PENDING", CHANGE), new LifecycleStart("PENDING", other)));

      assertEquals(List.of(CHANGE), transitions.transitions().stream().map(DescribedTransition::operation).toList());
      assertEquals(List.of(CHANGE), starts.starts().stream().map(LifecycleStart::operation).toList());
      assertEquals("PENDING → PAID", transition("PENDING", "PAID").text());
   }

   private static LifecyclePaths fan(int branches) {
      return paths(List.of("S"), IntStream.range(0, branches).mapToObj(index -> described("S", "A" + index))
            .toArray(DescribedTransition[]::new));
   }

   private static LifecyclePaths chain(int transitions) {
      return paths(List.of("S0"), IntStream.range(0, transitions)
            .mapToObj(index -> described("S" + index, "S" + (index + 1))).toArray(DescribedTransition[]::new));
   }

   private static LifecyclePaths paths(List<String> starts, DescribedTransition... transitions) {
      return new LifecycleGraph(
            new LifecycleStarts(starts.stream().map(state -> new LifecycleStart(state, CHANGE)).toList()),
            new DescribedTransitions(List.of(transitions))).paths();
   }

   private static DescribedTransition described(String from, String to) {
      return new DescribedTransition(transition(from, to), CHANGE);
   }

   private static List<List<String>> states(LifecyclePaths paths) {
      return paths.paths().stream().map(LifecyclePath::states).toList();
   }
}
