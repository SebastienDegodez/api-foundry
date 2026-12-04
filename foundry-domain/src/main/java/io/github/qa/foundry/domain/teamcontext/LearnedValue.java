package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;

/**
 * A value a team learned for a field (E4.2): {@code customer.id} =
 * {@code CUS-20931}.
 */
public record LearnedValue(MemoryField field, MemoryValue value) {
   /**
    * What a correction at this path with this JSON text teaches; nothing for a
    * credential field, a value that is not a safe scalar, or a path or value out
    * of bounds (§11 Données).
    */
   public static Optional<LearnedValue> corrected(String path, String json) {
      return MemoryField.learnedAt(path).filter(field -> !field.namesCredential())
            .flatMap(field -> MemoryValue.corrected(json).map(value -> new LearnedValue(field, value)));
   }

   /**
    * The learned value a person names by its field and value; none when either is
    * out of bounds, so that it is found nowhere.
    */
   public static Optional<LearnedValue> named(String field, String value) {
      return MemoryField.named(field)
            .flatMap(named -> MemoryValue.named(value).map(text -> new LearnedValue(named, text)));
   }
}
