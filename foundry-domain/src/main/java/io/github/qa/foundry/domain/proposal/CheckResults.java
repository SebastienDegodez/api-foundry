package io.github.qa.foundry.domain.proposal;

import java.util.List;

/** Results of checks of E1.10, in the order they ran. */
public final class CheckResults {
   private static final List<DeliveryCheck> CATALOGUE = List.of(DeliveryCheck.values());

   private final List<CheckResult> results;

   CheckResults(List<CheckResult> results) {
      this.results = List.copyOf(results);
   }

   /** Whether every check of the catalogue is here once, in catalogue order. */
   boolean coverTheCatalogue() {
      return results.stream().map(CheckResult::check).toList().equals(CATALOGUE);
   }

   CheckResults failed() {
      return new CheckResults(results.stream().filter(CheckResult::failed).toList());
   }

   boolean isEmpty() {
      return results.isEmpty();
   }

   List<CheckResult> asList() {
      return results;
   }

   @Override
   public String toString() {
      return results.toString();
   }
}
