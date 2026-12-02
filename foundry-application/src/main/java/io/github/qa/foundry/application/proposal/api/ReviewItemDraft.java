package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;

/**
 * Published record: an item submitted for a human decision, with the technique
 * and the versioned algorithm that produced it, its values and their origins
 * and what its producer reports about them (E1.8, E1.12), and the scenario it
 * comes from, if any (E1.3).
 */
public record ReviewItemDraft(OperationKey operation, String itemName, String technique,
      Optional<AlgorithmRef> algorithm, List<ValueDraft> values, List<NoteDraft> notes,
      Optional<ScenarioDraft> scenario, Optional<String> severity) {
   public ReviewItemDraft {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   /**
    * An item whose producer names no severity: {@code compatible} (E1.20).
    */
   public ReviewItemDraft(OperationKey operation, String itemName, String technique, Optional<AlgorithmRef> algorithm,
         List<ValueDraft> values, List<NoteDraft> notes, Optional<ScenarioDraft> scenario) {
      this(operation, itemName, technique, algorithm, values, notes, scenario, Optional.empty());
   }

   /** An item no scenario produced. */
   public ReviewItemDraft(OperationKey operation, String itemName, String technique, Optional<AlgorithmRef> algorithm,
         List<ValueDraft> values, List<NoteDraft> notes) {
      this(operation, itemName, technique, algorithm, values, notes, Optional.empty());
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
