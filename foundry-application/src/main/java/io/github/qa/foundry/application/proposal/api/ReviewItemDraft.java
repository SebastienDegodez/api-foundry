package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;

/**
 * Published record: an item submitted for a human decision, with the technique
 * and the versioned algorithm that produced it, its values and their origins
 * and what its producer reports about them (E1.8, E1.12), the scenario it comes
 * from, if any (E1.3), and the observed calls it stands for, if any (E2.16).
 */
public record ReviewItemDraft(OperationKey operation, String itemName, String technique,
      Optional<AlgorithmRef> algorithm, List<ValueDraft> values, List<NoteDraft> notes,
      Optional<ScenarioDraft> scenario, Optional<String> severity, Optional<Integer> observedCalls) {
   public ReviewItemDraft {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   /** An item that stands for no observed call. */
   public ReviewItemDraft(OperationKey operation, String itemName, String technique, Optional<AlgorithmRef> algorithm,
         List<ValueDraft> values, List<NoteDraft> notes, Optional<ScenarioDraft> scenario, Optional<String> severity) {
      this(operation, itemName, technique, algorithm, values, notes, scenario, severity, Optional.empty());
   }

   /** The same item, standing for that many observed calls (E2.16). */
   public ReviewItemDraft observing(int calls) {
      return new ReviewItemDraft(operation, itemName, technique, algorithm, values, notes, scenario, severity,
            Optional.of(calls));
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
