package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * The findings of one audit, in ruleset order then contract order (E1.9): empty
 * for a contract without defect.
 */
public record Findings(List<Finding> values) {
   public Findings {
      values = List.copyOf(values);
   }

   public long errors() {
      return count(RuleLevel.ERROR);
   }

   public long warnings() {
      return count(RuleLevel.WARNING);
   }

   /** The rules these findings cite, once each, in order. */
   public List<RuleCitation> citations() {
      return values.stream().map(Finding::citation).distinct().toList();
   }

   private long count(RuleLevel level) {
      return values.stream().filter(finding -> finding.level() == level).count();
   }
}
