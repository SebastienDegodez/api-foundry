package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.DivergenceImpact.BREAKING;
import static io.github.qa.foundry.domain.design.DivergenceImpact.NON_BREAKING;
import static io.github.qa.foundry.domain.design.DivergenceLevel.ERROR;
import static io.github.qa.foundry.domain.design.DivergenceLevel.INFO;
import static io.github.qa.foundry.domain.design.DivergenceLevel.WARNING;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.Locale;

/**
 * The catalogue of divergence rules at three levels (E2.11), the table of
 * {@code diff.classifier v1} between a contract and its traffic (PRD §8): a
 * call that leaves what the contract requires or allows breaks it, at the error
 * level; a status it does not declare is a warning; a header or a body property
 * it does not declare is information. A query parameter it does not declare is
 * the coverage's (E2.18, {@link TrafficCoverage}), never a divergence. In this
 * order.
 */
public enum DivergenceRule {
   REQUIRED_FIELD_ABSENT(BREAKING, ERROR), VALUE_OUTSIDE_TYPE(BREAKING, ERROR), VALUE_OUTSIDE_ENUM(BREAKING,
         ERROR), VALUE_OUTSIDE_BOUNDS(BREAKING, ERROR), STATUS_NOT_DECLARED(NON_BREAKING,
               WARNING), HEADER_NOT_DECLARED(NON_BREAKING, INFO), FIELD_NOT_DECLARED(NON_BREAKING, INFO);

   /** The algorithm every divergence cites. */
   public static final AlgorithmRef ALGORITHM = new AlgorithmRef("diff.classifier", 1);

   private final DivergenceImpact impact;
   private final DivergenceLevel level;

   DivergenceRule(DivergenceImpact impact, DivergenceLevel level) {
      this.impact = impact;
      this.level = level;
   }

   public DivergenceImpact impact() {
      return impact;
   }

   public DivergenceLevel level() {
      return level;
   }

   /** The rule as written: {@code required-field-absent}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
