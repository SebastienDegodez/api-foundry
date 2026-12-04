package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.Locale;
import java.util.Optional;

/**
 * How a team treats the divergences of one rule (E2.6): ignored, signalled, or
 * requiring a person's decision.
 */
public enum RuleTreatment {
   IGNORE, SIGNAL, REQUIRE_DECISION;

   /** The treatment as written: {@code require-decision}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }

   /** The treatment written so, none for any other text. */
   public static Optional<RuleTreatment> named(String identifier) {
      return Arrays.stream(values()).filter(treatment -> treatment.identifier().equals(identifier)).findFirst();
   }

   /**
    * The treatment of a rule no team set: a decision for an error, a signal
    * otherwise.
    */
   static RuleTreatment standard(DivergenceRule rule) {
      if (rule.level() == DivergenceLevel.ERROR) {
         return REQUIRE_DECISION;
      }
      return SIGNAL;
   }
}
