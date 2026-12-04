package io.github.qa.foundry.domain.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The minimal edit each departure of the traffic calls for (E2.10, E2.13), and
 * what the plan becomes once the editor refused some.
 */
class TrafficCorrectorTest {
   private static final OperationKey CREATE = new OperationKey("POST /orders");

   private final TrafficCorrector corrector = new TrafficCorrector();

   @Test
   void eachRuleItCanTellFromTrafficIsCorrected() {
      ContractDeparture status = departure("201", "body", List.of("status"), "value-outside-enum",
            List.of("\"SHIPPED\""));
      ContractDeparture email = departure("request", "body", List.of("customer", "email"), "required-field-absent",
            List.of());
      ContractDeparture accepted = departure("202", "status", List.of(), "status-not-declared", List.of());
      ContractDeparture history = new ContractDeparture(
            new DepartedField(new OperationKey("GET /orders/{orderId}/history"),
                  new FieldPlace("200", new FieldTrail("path", List.of("orderId")))),
            new DepartureCause(TrafficCorrector.OPERATION_NOT_DOCUMENTED, List.of()));

      TrafficCorrectionPlan plan = corrector.plan(List.of(status, email, accepted, history));

      assertEquals(
            List.of(new EnumExtension(status.field(), List.of("\"SHIPPED\"")), new RequiredRelease(email.field()),
                  new StatusDeclaration(CREATE, new AddedResponse("202", "Observed response")),
                  new OperationAddition(new OperationKey("GET /orders/{orderId}/history"),
                        new AddedOperation(List.of("orderId"), new AddedResponse("200", "Observed response")))),
            plan.edits());
      assertEquals(List.of(true, true, true, true), plan.values().stream().map(TrafficCorrection::corrected).toList());
   }

   @Test
   void anEnumerationWithoutANamedValueAndEveryOtherRuleAreLeftAsTheyAre() {
      ContractDeparture withheld = departure("201", "body", List.of("status"), "value-outside-enum", List.of());
      ContractDeparture type = departure("request", "body", List.of("total"), "value-outside-type", List.of());

      TrafficCorrectionPlan plan = corrector.plan(List.of(withheld, type));

      assertEquals(List.of(), plan.edits());
      assertEquals(List.of(CorrectionOutcome.VALUES_WITHHELD, CorrectionOutcome.RULE_NOT_CORRECTED),
            plan.values().stream().map(correction -> correction.verdict().outcome()).toList());
      assertEquals(List.of(false, false), plan.values().stream().map(TrafficCorrection::corrected).toList());
   }

   @Test
   void anEditTheEditorRefusedLeavesItsDepartureAsItIs() {
      ContractDeparture status = departure("201", "body", List.of("status"), "value-outside-enum", List.of("\"X\""));
      ContractDeparture email = departure("request", "body", List.of("email"), "required-field-absent", List.of());
      TrafficCorrectionPlan plan = corrector.plan(List.of(status, email));

      TrafficCorrectionPlan applied = plan.refusing(List.of(new RequiredRelease(email.field())));

      assertEquals(List.of(new EnumExtension(status.field(), List.of("\"X\""))), applied.edits());
      assertEquals(Optional.empty(), applied.values().get(1).verdict().edit());
      assertEquals(CorrectionOutcome.LAYOUT_NOT_SUPPORTED, applied.values().get(1).verdict().outcome());
      assertEquals(plan, plan.refusing(List.of()));
   }

   @Test
   void anEnumerationIsExtendedByAtLeastOneValue() {
      assertThrows(IllegalArgumentException.class,
            () -> new EnumExtension(departure("201", "body", List.of("s"), "x", List.of()).field(), List.of()));
   }

   private static ContractDeparture departure(String part, String location, List<String> names, String rule,
         List<String> values) {
      return new ContractDeparture(new DepartedField(CREATE, new FieldPlace(part, new FieldTrail(location, names))),
            new DepartureCause(rule, values));
   }
}
