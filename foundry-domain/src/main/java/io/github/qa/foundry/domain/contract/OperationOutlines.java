package io.github.qa.foundry.domain.contract;

import java.util.List;

/** The operations of a contract outline, in contract order (E1.9). */
public record OperationOutlines(List<OperationOutline> values) {
   public OperationOutlines {
      values = List.copyOf(values);
   }
}
