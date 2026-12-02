package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;

/**
 * Published record: an item submitted for a human decision, with the technique
 * and the versioned algorithm that produced it, its values and their origins
 * and what its producer reports about them (E1.8, E1.12).
 */
public record ReviewItemDraft(OperationKey operation, String itemName, String technique,
      Optional<AlgorithmRef> algorithm, List<ValueDraft> values, List<NoteDraft> notes) {
   public ReviewItemDraft {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   /** An item whose technique runs no catalogue algorithm and traces no value. */
   public ReviewItemDraft(OperationKey operation, String itemName, String technique) {
      this(operation, itemName, technique, Optional.empty());
   }

   /** An item whose producer traces no value. */
   public ReviewItemDraft(OperationKey operation, String itemName, String technique, Optional<AlgorithmRef> algorithm) {
      this(operation, itemName, technique, algorithm, List.of(), List.of());
   }
}
