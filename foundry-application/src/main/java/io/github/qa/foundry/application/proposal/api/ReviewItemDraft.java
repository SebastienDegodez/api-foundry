package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * Published record: an item submitted for a human decision, with the technique
 * and the versioned algorithm that produced it.
 */
public record ReviewItemDraft(OperationKey operation, String itemName, String technique,
      Optional<AlgorithmRef> algorithm) {
   /** An item whose technique runs no catalogue algorithm. */
   public ReviewItemDraft(OperationKey operation, String itemName, String technique) {
      this(operation, itemName, technique, Optional.empty());
   }
}
