package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.Optional;

/**
 * What produced a review item: its producer, the technique, as text
 * ({@code nominal}), and the versioned algorithm it ran when it has one
 * (E1.12), and its trace, its values with their origins and the notes on them
 * (E1.8), and the scenario it comes from, if any (E1.3).
 */
public record Provenance(Producer producer, ItemTrace trace) {
   public Provenance(String technique, Optional<AlgorithmRef> algorithm, ItemValues traced, TraceSource source) {
      this(new Producer(technique, algorithm), new ItemTrace(traced, source));
   }

   public Provenance(String technique, Optional<AlgorithmRef> algorithm, ItemValues traced,
         Optional<ScenarioProvenance> scenario) {
      this(technique, algorithm, traced, TraceSource.of(scenario));
   }

   /** The provenance of an item no scenario produced. */
   public Provenance(String technique, Optional<AlgorithmRef> algorithm, ItemValues traced) {
      this(technique, algorithm, traced, Optional.empty());
   }

   /** The provenance of a technique that runs no catalogue algorithm, untraced. */
   public Provenance(String technique) {
      this(technique, Optional.empty());
   }

   /** The provenance of an item whose values are not traced. */
   public Provenance(String technique, Optional<AlgorithmRef> algorithm) {
      this(technique, algorithm, ItemValues.none());
   }

   /** The same provenance, one of its values corrected by the reviewer (E5.1). */
   Provenance corrected(Correction correction) {
      return new Provenance(producer, trace.corrected(correction));
   }

   /** The technique, as text ({@code nominal}). */
   public String technique() {
      return producer.technique();
   }

   /** The versioned algorithm the technique ran, when it has one (E1.12). */
   public Optional<AlgorithmRef> algorithm() {
      return producer.algorithm();
   }

   /** Its values with their origins, and the notes on them (E1.8). */
   public ItemValues traced() {
      return trace.traced();
   }

   /** The scenario the item comes from, if any (E1.3). */
   public Optional<ScenarioProvenance> scenario() {
      return trace.scenario();
   }

   /** The observed calls the item stands for, if any (E2.16). */
   public Optional<RepresentedCalls> representedCalls() {
      return trace.calls();
   }

   /**
    * Its confidence score, from the origins of its values (E4.3, E4.6): read again
    * from the values each time, so a correction rescores the item.
    */
   public ConfidenceScore confidence() {
      return ConfidenceScore.of(traced());
   }

   public List<ValueProvenance> values() {
      return trace.values();
   }

   public List<ItemNote> notes() {
      return trace.notes();
   }
}
