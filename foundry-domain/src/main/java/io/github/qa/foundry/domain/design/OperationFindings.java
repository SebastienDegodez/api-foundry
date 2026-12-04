package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/**
 * The operations of a contract no call matched, in contract order, and the
 * operations the calls used that it does not document, in the order their first
 * call arrived (E2.18).
 */
public record OperationFindings(List<OperationKey> unobserved, List<UndocumentedOperation> undocumented) {
   public OperationFindings {
      unobserved = List.copyOf(unobserved);
      undocumented = List.copyOf(undocumented);
   }
}
