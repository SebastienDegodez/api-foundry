package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.Map;
import java.util.function.Function;

/**
 * Decides the minimal edit that brings a contract in line with each departure
 * of its traffic (E2.10, E2.13): the values a divergence names join the field's
 * enumeration, none named leaves it as it is ({@code values-withheld}); a field
 * the traffic leaves out leaves its object's {@code required}; a status it
 * answers is declared, « Observed response »; an operation it uses and the
 * contract does not document is added with its path parameters and its status.
 * Every other rule is never corrected from traffic alone: a type, a bound, an
 * undeclared header or property cannot be told without guessing.
 */
public final class TrafficCorrector {
   /**
    * The rule of an operation the traffic uses and the contract does not document.
    */
   public static final String OPERATION_NOT_DOCUMENTED = "operation-not-documented";
   /** The description of every response the traffic adds. */
   public static final String OBSERVED_RESPONSE = "Observed response";

   private static final Map<String, Function<ContractDeparture, CorrectionVerdict>> CORRECTIONS = Map.of(
         "value-outside-enum", TrafficCorrector::enumeration, "required-field-absent",
         departure -> CorrectionVerdict.corrected(new RequiredRelease(departure.field())), "status-not-declared",
         departure -> CorrectionVerdict
               .corrected(new StatusDeclaration(departure.field().operation(), observed(departure))),
         OPERATION_NOT_DOCUMENTED,
         departure -> CorrectionVerdict.corrected(new OperationAddition(departure.field().operation(),
               new AddedOperation(departure.field().place().trail().names(), observed(departure)))));

   /** One correction per departure, in their order. */
   public TrafficCorrectionPlan plan(List<ContractDeparture> departures) {
      return new TrafficCorrectionPlan(departures.stream()
            .map(departure -> new TrafficCorrection(departure,
                  CORRECTIONS.getOrDefault(departure.cause().rule(),
                        any -> CorrectionVerdict.left(CorrectionOutcome.RULE_NOT_CORRECTED)).apply(departure)))
            .toList());
   }

   private static CorrectionVerdict enumeration(ContractDeparture departure) {
      List<String> values = departure.cause().values();
      if (values.isEmpty()) {
         return CorrectionVerdict.left(CorrectionOutcome.VALUES_WITHHELD);
      }
      return CorrectionVerdict.corrected(new EnumExtension(departure.field(), values));
   }

   private static AddedResponse observed(ContractDeparture departure) {
      return new AddedResponse(departure.field().place().part(), OBSERVED_RESPONSE);
   }
}
