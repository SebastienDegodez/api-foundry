package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The divergences between a contract and its traffic (E2.9, E2.11), operation
 * by operation in contract order: only an operation some call reached and that
 * diverges; an operation no call reached is never listed (E2.10).
 */
public record ContractDivergences(List<DivergentOperation> operations) {
   public ContractDivergences {
      operations = List.copyOf(operations);
   }
}
