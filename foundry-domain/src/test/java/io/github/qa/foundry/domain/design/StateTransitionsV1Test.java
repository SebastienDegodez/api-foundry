package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.LifecycleContracts.STATUS;
import static io.github.qa.foundry.domain.design.LifecycleContracts.contract;
import static io.github.qa.foundry.domain.design.LifecycleContracts.example;
import static io.github.qa.foundry.domain.design.LifecycleContracts.link;
import static io.github.qa.foundry.domain.design.LifecycleContracts.linked;
import static io.github.qa.foundry.domain.design.LifecycleContracts.operation;
import static io.github.qa.foundry.domain.design.LifecycleContracts.orders;
import static io.github.qa.foundry.domain.design.LifecycleContracts.transition;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The lifecycles {@code state.transitions v1} reads in a contract (E3.5, §8):
 * their state field, their starts, the transitions the examples describe along
 * the links, and the bounds on hostile contracts.
 */
class StateTransitionsV1Test {
   private final StateTransitionsV1 algorithm = new StateTransitionsV1();

   @Test
   void theExamplesDescribeTheTransitionsAlongTheLinks() {
      Lifecycles lifecycles = algorithm.lifecycles(linked(orders()));

      Lifecycle lifecycle = lifecycles.lifecycles().getFirst();
      assertEquals(1, lifecycles.lifecycles().size());
      assertEquals("status", lifecycle.field().name());
      assertEquals(List.of("PENDING", "PAID", "SHIPPED", "CANCELLED"), lifecycle.field().states());
      assertEquals(List.of(new LifecycleStart("PENDING", orders().operations().operations().getFirst())),
            lifecycle.graph().starts().starts());
      assertEquals(List.of(transition("PENDING", "PAID"), transition("PAID", "SHIPPED")),
            lifecycle.graph().transitions().pairs());
      assertEquals(List.of("POST /orders/{orderId}/payments", "POST /orders/{orderId}/shipment"), lifecycle.graph()
            .transitions().transitions().stream().map(described -> described.operation().key().value()).toList());
      assertEquals(List.of(), lifecycles.omissions().omissions());
   }

   @Test
   void theTeamsLinksDescribeTransitionsTooAfterTheContracts() {
      WorkflowContract contract = contract(
            operation("POST /orders", "createOrder", List.of(STATUS),
                  List.of(example("creee", Map.of(), Map.of("/id", "ORD-1", "/status", "PENDING")))),
            operation("POST /orders/{orderId}/payments", "payOrder", List.of(STATUS),
                  List.of(example("payee", Map.of("orderId", "ORD-1"), Map.of("/status", "PAID")))));
      ProducerLinks team = new ProducerLinks(List.of(new ProducerLink(new OperationKey("POST /orders"),
            new TracedLink(link("payOrder", "path.orderId", "$response.body#/id"), LinkSource.DICTIONARY))));

      assertEquals(List.of(transition("PENDING", "PAID")), algorithm.lifecycles(new LinkedContract(contract, team))
            .lifecycles().getFirst().graph().transitions().pairs());
      assertEquals(List.of(),
            algorithm.lifecycles(linked(contract)).lifecycles().getFirst().graph().transitions().pairs());
   }

   @Test
   void nothingIsDescribedWithoutAgreeingExamplesOrAChangeOfState() {
      assertEquals(List.of(), pairs(target("ORD-2", "PAID"), "$response.body#/id"));
      assertEquals(List.of(), pairs(target("ORD-1", "PENDING"), "$response.body#/id"));
      assertEquals(List.of(), pairs(target("ORD-1", "LOST"), "$response.body#/id"));
      assertEquals(List.of(), pairs(target("ORD-1", "PAID"), "$response.header.Location"));
      assertEquals(List.of(), pairs(target("ORD-1", "PAID"), "$response.body#/missing"));
      assertEquals(List.of(transition("PENDING", "PAID")), pairs(target("ORD-1", "PAID"), "$response.body#/id"));
   }

   @Test
   void aReadIsNeitherAStartNorATransitionAndAnOperationWithAPathParameterIsNoStart() {
      WorkflowContract contract = contract(
            operation("GET /orders", "listOrders", List.of(STATUS),
                  List.of(example("liste", Map.of(), Map.of("/id", "ORD-1", "/status", "PENDING"))),
                  link("readOrder", "orderId", "$response.body#/id")),
            operation("GET /orders/{orderId}", "readOrder", List.of(STATUS),
                  List.of(example("lue", Map.of("orderId", "ORD-1"), Map.of("/status", "PAID")))),
            operation("PUT /orders/{orderId}", "putOrder", List.of(STATUS),
                  List.of(example("remplacee", Map.of("orderId", "ORD-1"), Map.of("/status", "SHIPPED")))));

      LifecycleGraph graph = algorithm.lifecycles(linked(contract)).lifecycles().getFirst().graph();

      assertEquals(List.of(), graph.starts().starts());
      assertEquals(List.of(), graph.transitions().pairs());
   }

   @Test
   void theFirstExampleOfEachStartStateWins() {
      WorkflowContract contract = contract(operation("POST /orders", "createOrder", List.of(STATUS),
            List.of(example("une", Map.of(), Map.of("/status", "PENDING")),
                  example("deux", Map.of(), Map.of("/status", "PENDING")),
                  example("inconnue", Map.of(), Map.of("/status", "LOST")),
                  example("payee", Map.of(), Map.of("/status", "PAID")))));

      assertEquals(List.of("PENDING", "PAID"), algorithm.lifecycles(linked(contract)).lifecycles().getFirst().graph()
            .starts().starts().stream().map(LifecycleStart::state).toList());
   }

   @Test
   void onlyAnEnumeratedFieldNamedLikeAStateMakesALifecycleAtMostFive() {
      List<EnumeratedField> fields = IntStream.range(0, 7)
            .mapToObj(index -> new EnumeratedField("step" + index + "Status", List.of("A", "B"))).toList();
      WorkflowContract contract = contract(operation("POST /a", "a",
            List.of(new EnumeratedField("currency", List.of("EUR")), new EnumeratedField("statusCode", List.of("OK")),
                  new EnumeratedField("State", List.of("X"))),
            List.of()), operation("POST /b", "b", fields, List.of()));

      Lifecycles lifecycles = algorithm.lifecycles(linked(contract));

      assertEquals(List.of("State", "step0Status", "step1Status", "step2Status", "step3Status"),
            lifecycles.lifecycles().stream().map(lifecycle -> lifecycle.field().name()).toList());
      assertEquals(List.of(new WorkflowOmission("lifecycle", 3)), lifecycles.omissions().omissions());
   }

   @Test
   void atMostFiftyOperationsALifecycle() {
      WorkflowOperation[] operations = IntStream.range(0, 51)
            .mapToObj(index -> operation("POST /o" + index, "o" + index, List.of(STATUS),
                  List.of(example("e", Map.of(), Map.of("/status", index < 50 ? "PENDING" : "PAID")))))
            .toArray(WorkflowOperation[]::new);

      assertEquals(List.of("PENDING"), algorithm.lifecycles(linked(contract(operations))).lifecycles().getFirst()
            .graph().starts().starts().stream().map(LifecycleStart::state).toList());
   }

   @Test
   void atMostTenThousandPairsOfExamplesALifecycle() {
      assertEquals(List.of(), pairOmissions(100));
      assertEquals(List.of(new WorkflowOmission("pair", 1)), pairOmissions(101));
   }

   private List<WorkflowOmission> pairOmissions(int producerExamples) {
      WorkflowContract contract = contract(
            operation("POST /orders", "createOrder", List.of(STATUS),
                  IntStream.range(0, producerExamples)
                        .mapToObj(index -> example("c" + index, Map.of(), Map.of("/id", "X" + index))).toList(),
                  link("payOrder", "orderId", "$response.body#/id")),
            operation("POST /orders/{orderId}/payments", "payOrder", List.of(STATUS), IntStream.range(0, 100)
                  .mapToObj(index -> example("p" + index, Map.of("orderId", "Y"), Map.of())).toList()));
      return algorithm.lifecycles(linked(contract)).omissions().omissions();
   }

   private List<StateTransition> pairs(NamedExample target, String expression) {
      WorkflowContract contract = contract(
            operation("POST /orders", "createOrder", List.of(STATUS),
                  List.of(example("creee", Map.of(), Map.of("/id", "ORD-1", "/status", "PENDING"))),
                  link("payOrder", "orderId", expression)),
            operation("POST /orders/{orderId}/payments", "payOrder", List.of(STATUS), List.of(target)));
      return algorithm.lifecycles(linked(contract)).lifecycles().getFirst().graph().transitions().pairs();
   }

   private static NamedExample target(String order, String state) {
      return example("cible", Map.of("orderId", order), Map.of("/status", state));
   }

   @Test
   void aStateFieldIsNamedStatusOrStateOrEndsWithIt() {
      assertEquals(List.of(true, true, true, true, false, false),
            List.of("status", "orderStatus", "order_state", "STATE", "statusCode", "name").stream()
                  .map(StateField::names).toList());
      assertEquals(Optional.empty(), new StateField(STATUS).stateOf(example("x", Map.of(), Map.of("/state", "PAID"))));
   }
}
