package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * The field that holds the state of a resource (E3.5, §8): a top-level property
 * of a success body the contract enumerates, named {@code status} or
 * {@code state}, or ending with it, letters and digits only, case ignored
 * ({@code orderStatus}); its states are the enumerated values, in contract
 * order.
 */
public record StateField(EnumeratedField field) {
   private static final List<String> ENDINGS = List.of("status", "state");
   private static final String POINTER = "/";

   /** Whether a property of that name holds a state. */
   static boolean names(String property) {
      String normalized = ValueField.normalized(property);
      return ENDINGS.stream().anyMatch(normalized::endsWith);
   }

   public String name() {
      return field.name();
   }

   public List<String> states() {
      return field.values();
   }

   /** Whether the success body of the operation holds it. */
   boolean heldBy(WorkflowOperation operation) {
      return operation.fields().contains(field);
   }

   /** Whether it enumerates that state. */
   boolean enumerates(String state) {
      return field.values().contains(state);
   }

   /** The state the success body of the example answers, one it enumerates. */
   Optional<String> stateOf(NamedExample example) {
      return Optional.ofNullable(example.scalars().body().get(POINTER + field.name())).filter(this::enumerates);
   }
}
