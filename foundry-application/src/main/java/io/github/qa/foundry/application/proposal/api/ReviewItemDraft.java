package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/**
 * Published record: an item submitted for a human decision, with its values and
 * their origins and what its producer reports about them (E1.8).
 */
public record ReviewItemDraft(OperationKey operation, String itemName, String technique, List<ValueDraft> values,
      List<NoteDraft> notes) {
   public ReviewItemDraft {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   /** An item whose producer traces no value. */
   public ReviewItemDraft(OperationKey operation, String itemName, String technique) {
      this(operation, itemName, technique, List.of(), List.of());
   }
}
