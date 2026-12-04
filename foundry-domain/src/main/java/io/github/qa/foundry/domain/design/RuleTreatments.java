package io.github.qa.foundry.domain.design;

import java.util.Map;

/**
 * The treatment a team sets for some rules of the catalogue (E2.6); a rule it
 * does not set requires a decision when it is an error, and is signalled
 * otherwise.
 */
public record RuleTreatments(Map<DivergenceRule, RuleTreatment> values) {
   public RuleTreatments {
      values = Map.copyOf(values);
   }

   public static RuleTreatments standard() {
      return new RuleTreatments(Map.of());
   }

   /** The treatment of this rule. */
   public RuleTreatment of(DivergenceRule rule) {
      return values.getOrDefault(rule, RuleTreatment.standard(rule));
   }
}
