package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/**
 * The coverage of one operation: the techniques of the items that would leave
 * for it, once each, in item order, none when no item covers it.
 */
public record OperationCoverage(OperationKey operation, List<TechniqueCode> techniques) {
   public OperationCoverage {
      techniques = List.copyOf(techniques);
   }

   /** Whether a nominal example covers it. */
   public boolean hasNominal() {
      return techniques.stream().anyMatch(TechniqueCode::isNominal);
   }

   /** Whether an example of a declared error response covers it. */
   public boolean hasError() {
      return techniques.stream().anyMatch(TechniqueCode::answersError);
   }
}
