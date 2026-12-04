package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.LifecycleContracts.STATUS;
import static io.github.qa.foundry.domain.design.LifecycleContracts.linked;
import static io.github.qa.foundry.domain.design.LifecycleContracts.operation;
import static io.github.qa.foundry.domain.design.LifecycleContracts.orders;
import static io.github.qa.foundry.domain.design.LifecycleContracts.transition;
import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The coverage of the lifecycles in transitions (E3.5, §14): possible, those
 * the examples describe and those the team declares, each pair once; covered,
 * the described ones; missing, the declared ones no example describes.
 */
class LifecycleCoverageTest {
   private final StateTransitionsV1 algorithm = new StateTransitionsV1();

   @Test
   void aDeclaredTransitionNoExampleDescribesIsPossibleAndMissing() {
      LifecycleCoverage coverage = algorithm.lifecycles(linked(orders())).coverage(declared(status("PENDING", "PAID"),
            status("PAID", "SHIPPED"), status("PENDING", "CANCELLED"), status("PENDING", "CANCELLED")));

      assertEquals(new TransitionTally(2, 3), coverage.tally());
      assertEquals(List.of(status("PENDING", "CANCELLED")), coverage.missing());
   }

   @Test
   void theDescribedTransitionsAloneAreAllCovered() {
      LifecycleCoverage coverage = algorithm.lifecycles(linked(orders())).coverage(DeclaredTransitions.none());

      assertEquals(new TransitionTally(2, 2), coverage.tally());
      assertEquals(List.of(), coverage.missing());
   }

   @Test
   void aDeclaredTransitionBelongsToTheFirstLifecycleOfItsFieldThatEnumeratesItsFromElseItsTo() {
      EnumeratedField refunds = new EnumeratedField("status", List.of("REFUNDED", "SETTLED"));
      Lifecycles lifecycles = algorithm.lifecycles(
            linked(LifecycleContracts.contract(operation("POST /orders", "createOrder", List.of(STATUS), List.of()),
                  operation("POST /refunds", "createRefund", List.of(refunds), List.of()))));
      Lifecycle orders = lifecycles.lifecycles().getFirst();
      Lifecycle refundLifecycle = lifecycles.lifecycles().getLast();
      List<DeclaredTransition> all = List.of(status("SETTLED", "PAID"), status("LOST", "REFUNDED"),
            status("LOST", "FOUND"), new DeclaredTransition("phase", transition("PENDING", "PAID")),
            status("PAID", "SETTLED"));
      DeclaredTransitions declared = new DeclaredTransitions(all);

      assertEquals(List.of(status("PAID", "SETTLED")), declared.of(orders, lifecycles.lifecycles()));
      assertEquals(List.of(status("SETTLED", "PAID"), status("LOST", "REFUNDED")),
            declared.of(refundLifecycle, lifecycles.lifecycles()));
      assertEquals(new TransitionTally(0, 3), lifecycles.coverage(declared).tally());
   }

   @Test
   void noLifecycleReportsNoneOnNone() {
      LifecycleCoverage coverage = algorithm
            .lifecycles(linked(LifecycleContracts.contract(operation("GET /health", "health", List.of(), List.of()))))
            .coverage(declared(status("PENDING", "PAID")));

      assertEquals(new TransitionTally(0, 0), coverage.tally());
      assertEquals(List.of(), coverage.missing());
   }

   private static DeclaredTransitions declared(DeclaredTransition... transitions) {
      return new DeclaredTransitions(List.of(transitions));
   }

   private static DeclaredTransition status(String from, String to) {
      return new DeclaredTransition("status", transition(from, to));
   }
}
