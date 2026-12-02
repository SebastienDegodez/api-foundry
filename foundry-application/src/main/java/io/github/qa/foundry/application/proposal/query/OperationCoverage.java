package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Set;

/**
 * The coverage of one operation: the technique codes of the items that would
 * leave for it, once each, in item order ({@code nominal},
 * {@code declared-error}…), none when no item covers it. The codes are those
 * Test design publishes in each review item (E1.2, E1.17).
 */
public record OperationCoverage(OperationKey operation, List<String> techniques) {
   private static final String NOMINAL = "nominal";
   /** The techniques of the error responses the contract declares. */
   private static final Set<String> ERRORS = Set.of("declared-error", "constraint-negative");

   public OperationCoverage {
      techniques = List.copyOf(techniques);
   }

   /** Whether a nominal example covers it. */
   public boolean hasNominal() {
      return techniques.contains(NOMINAL);
   }

   /** Whether an example of a declared error response covers it. */
   public boolean hasError() {
      return techniques.stream().anyMatch(ERRORS::contains);
   }
}
