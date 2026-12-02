package io.github.qa.foundry.application.proposal.query;

import java.util.Set;

/**
 * The code of the technique that produced a review item, as Test design
 * publishes it in each {@code ReviewItemDraft} ({@code nominal},
 * {@code declared-error}, {@code constraint-negative}, {@code boundary-values},
 * {@code equivalence-partitions}, {@code gherkin}).
 */
public record TechniqueCode(String value) {
   private static final String NOMINAL = "nominal";
   /**
    * The techniques of the error responses the contract declares (E1.2, E1.17).
    */
   private static final Set<String> ERRORS = Set.of("declared-error", "constraint-negative");

   public boolean isNominal() {
      return NOMINAL.equals(value);
   }

   /** Whether it designs the example of a declared error response. */
   public boolean answersError() {
      return ERRORS.contains(value);
   }
}
