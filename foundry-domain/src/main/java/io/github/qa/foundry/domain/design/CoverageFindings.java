package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * What a measure found: the operations in both directions and the query
 * parameters the operations do not declare (E2.18).
 */
public record CoverageFindings(OperationFindings operations, List<UndocumentedParameter> parameters) {
   public CoverageFindings {
      parameters = List.copyOf(parameters);
   }
}
