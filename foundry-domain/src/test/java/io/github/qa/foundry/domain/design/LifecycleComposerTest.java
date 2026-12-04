package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.LifecycleContracts.STATUS;
import static io.github.qa.foundry.domain.design.LifecycleContracts.contract;
import static io.github.qa.foundry.domain.design.LifecycleContracts.example;
import static io.github.qa.foundry.domain.design.LifecycleContracts.link;
import static io.github.qa.foundry.domain.design.LifecycleContracts.linked;
import static io.github.qa.foundry.domain.design.LifecycleContracts.operation;
import static io.github.qa.foundry.domain.design.LifecycleContracts.orders;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * One workflow per path of each lifecycle (E3.5, E3.4): its steps grounded as
 * the steps of a scenario, its id, title and reference, and what the bounds
 * left.
 */
class LifecycleComposerTest {
   private final StateTransitionsV1 algorithm = new StateTransitionsV1();
   private final LifecycleComposer composer = new LifecycleComposer();

   @Test
   void aPathGivesAGroundedWorkflowCheckingEachStateItLeadsTo() {
      LinkedContract contract = linked(orders());

      ComposedWorkflows composed = composer.compose(algorithm.lifecycles(contract), contract, Set.of());

      ScenarioWorkflow workflow = composed.workflows().getFirst();
      assertEquals(1, composed.workflows().size());
      assertTrue(workflow.built());
      assertEquals("status-pending-paid-shipped", workflow.heading().id().value());
      assertEquals("status: PENDING → PAID → SHIPPED", workflow.heading().title().name());
      assertEquals("state-transitions#status-pending-paid-shipped", workflow.heading().title().reference().text());
      List<GroundedStep> steps = grounded(workflow);
      assertEquals(List.of("createOrder", "payOrder", "shipOrder"),
            steps.stream().map(step -> step.call().id().value()).toList());
      assertEquals(List.of("$statusCode == 200", "$response.body#/status == 'PAID'"),
            steps.get(1).wiring().criteria().conditions());
      assertEquals(List.of(1, 2, 3), workflow.steps().steps().stream().map(step -> step.heading().position()).toList());
      assertEquals(List.of("PENDING", "PENDING → PAID", "PAID → SHIPPED"),
            workflow.steps().steps().stream().map(step -> step.heading().text()).toList());
      assertEquals(List.of(), composed.omissions().omissions());
   }

   @Test
   void aTakenIdGetsARankAndAStepThatCannotBeGroundedLeavesTheWorkflowUnbuilt() {
      WorkflowContract contract = contract(
            operation("POST /orders", "createOrder", List.of(STATUS),
                  List.of(example("creee", Map.of(), Map.of("/id", "ORD-1", "/status", "PENDING"))),
                  link("payOrder", "orderId", "$response.body#/id")),
            operation("POST /orders/{orderId}/payments", "payOrder", List.of(STATUS),
                  List.of(example("payee", Map.of("orderId", "ORD-1"), Map.of("/status", "PAID")))));
      LinkedContract linked = linked(contract);
      Lifecycles lifecycles = algorithm.lifecycles(linked);
      LinkedContract unlinked = linked(contract(
            operation("POST /orders", "createOrder", List.of(STATUS),
                  List.of(example("creee", Map.of(), Map.of("/id", "ORD-1", "/status", "PENDING")))),
            operation("POST /orders/{orderId}/payments", "payOrder", List.of(STATUS),
                  List.of(example("payee", Map.of("orderId", "ORD-1"), Map.of("/status", "PAID"))))));

      ScenarioWorkflow workflow = composer.compose(lifecycles, unlinked, Set.of("status-pending-paid")).workflows()
            .getFirst();

      assertEquals("status-pending-paid-2", workflow.heading().id().value());
      assertFalse(workflow.built());
   }

   @Test
   void eachLifecycleStoppedOnABoundCountsOnePath() {
      WorkflowOperation[] operations = IntStream.range(0, 22)
            .mapToObj(index -> index == 0
                  ? operation("POST /orders", "createOrder", List.of(new EnumeratedField("status", states())),
                        List.of(example("creee", Map.of(), Map.of("/id", "ORD-1", "/status", "PENDING"))),
                        IntStream.range(1, 22).mapToObj(target -> link("o" + target, "orderId", "$response.body#/id"))
                              .toArray(ContractLink[]::new))
                  : operation("POST /orders/{orderId}/o" + index, "o" + index,
                        List.of(new EnumeratedField("status", states())),
                        List.of(example("e", Map.of("orderId", "ORD-1"), Map.of("/status", "S" + index)))))
            .toArray(WorkflowOperation[]::new);
      LinkedContract contract = linked(contract(operations));

      ComposedWorkflows composed = composer.compose(algorithm.lifecycles(contract), contract, Set.of());

      assertEquals(PathSearch.MOST_PATHS, composed.workflows().size());
      assertEquals(List.of(new WorkflowOmission("path", 1)), composed.omissions().omissions());
   }

   @Test
   void workflowIdsAreAsciiBoundedAndUnique() {
      WorkflowIds ids = new WorkflowIds(Set.of("status-a"), "lifecycle");

      assertEquals("status-a-2", ids.next("status-A").value());
      assertEquals("status-a-3", ids.next("status A").value());
      assertEquals("lifecycle", ids.next("日本").value());
      assertEquals("x".repeat(WorkflowIds.LONGEST_ID), ids.next("x".repeat(70)).value());
      assertEquals("a".repeat(63), ids.next("a".repeat(63) + " c").value());
      assertEquals("order_state-open", ids.next("-order_state--OPEN-").value());
   }

   private static List<String> states() {
      return Stream.concat(Stream.of("PENDING"), IntStream.range(1, 22).mapToObj(index -> "S" + index)).toList();
   }

   private static List<GroundedStep> grounded(ScenarioWorkflow workflow) {
      return workflow.steps().steps().stream().map(ComposedStep::verdict).filter(GroundedStep.class::isInstance)
            .map(GroundedStep.class::cast).toList();
   }
}
