package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;

/**
 * Published record: an item submitted for a human decision, with its values and
 * their origins and what its producer reports about them (E1.8), and the
 * scenario it comes from, if any (E1.3).
 */
public record ReviewItemDraft(OperationKey operation, String itemName, String technique, List<ValueDraft> values,
      List<NoteDraft> notes, Optional<ScenarioDraft> scenario) {
   public ReviewItemDraft {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   /** An item no scenario produced. */
   public ReviewItemDraft(OperationKey operation, String itemName, String technique, List<ValueDraft> values,
         List<NoteDraft> notes) {
      this(operation, itemName, technique, values, notes, Optional.empty());
   }

   /** An item whose producer traces no value. */
   public ReviewItemDraft(OperationKey operation, String itemName, String technique) {
      this(operation, itemName, technique, List.of(), List.of());
   }
}
