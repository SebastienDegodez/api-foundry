package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;
import java.util.stream.Stream;

/**
 * A path of a lifecycle (E3.5): its start, then the described transitions it
 * follows, each leading to a state not visited before.
 */
public record LifecyclePath(LifecycleStart start, List<DescribedTransition> transitions) {
   public LifecyclePath {
      transitions = List.copyOf(transitions);
   }

   static LifecyclePath from(LifecycleStart start) {
      return new LifecyclePath(start, List.of());
   }

   /** The same path, one transition further. */
   LifecyclePath then(DescribedTransition next) {
      return new LifecyclePath(start, Stream.concat(transitions.stream(), Stream.of(next)).toList());
   }

   /** The state it ends in. */
   String end() {
      return states().getLast();
   }

   /** Its states in order: {@code PENDING}, {@code PAID}, {@code SHIPPED}. */
   List<String> states() {
      return Stream.concat(Stream.of(start.state()), transitions.stream().map(next -> next.transition().to())).toList();
   }

   /** Whether it already visits that state. */
   boolean visits(String state) {
      return states().contains(state);
   }

   /** Whether it follows at least one transition. */
   boolean moves() {
      return !transitions.isEmpty();
   }

   /**
    * The steps of its workflow, as matched steps (E3.4): the start's operation,
    * then each transition's, each capturing the state it leads to in the field.
    */
   List<MatchedStep> steps(StateField field) {
      return Stream.concat(Stream.of(step(field, start.operation(), start.state())),
            transitions.stream().map(next -> step(field, next.operation(), next.transition().to()))).toList();
   }

   /** The text of each step: its state, then each transition. */
   List<String> texts() {
      return Stream.concat(Stream.of(start.state()), transitions.stream().map(next -> next.transition().text()))
            .toList();
   }

   private static MatchedStep step(StateField field, WorkflowOperation operation, String state) {
      SequencedMap<String, String> captures = new LinkedHashMap<>();
      captures.put(field.name(), state);
      return new MatchedStep(operation.key(), captures);
   }
}
