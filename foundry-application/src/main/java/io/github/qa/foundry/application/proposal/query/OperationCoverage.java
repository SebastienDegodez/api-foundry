package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/**
 * The coverage of one operation: the technique codes of the items that would
 * leave for it, once each, in item order ({@code nominal},
 * {@code declared-error}…), none when no item covers it.
 */
public record OperationCoverage(OperationKey operation, List<String> techniques) {
   public OperationCoverage {
      techniques = List.copyOf(techniques);
   }
}
