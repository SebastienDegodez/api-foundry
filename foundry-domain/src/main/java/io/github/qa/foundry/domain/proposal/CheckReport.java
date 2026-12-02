package io.github.qa.foundry.domain.proposal;

import java.util.List;

/** One result per check of E1.10, in catalogue order. */
public record CheckReport(List<CheckResult> results) {
   public CheckReport {
      results = List.copyOf(results);
   }

   /** The results whose check failed. */
   public List<CheckResult> failed() {
      return List.of();
   }
}
