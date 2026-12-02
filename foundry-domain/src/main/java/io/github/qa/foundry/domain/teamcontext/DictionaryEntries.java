package io.github.qa.foundry.domain.teamcontext;

import java.util.List;

/**
 * What a team dictionary holds (E1.1, PRD §10): the field it targets and its
 * values as text, in file order.
 */
public record DictionaryEntries(String field, List<String> values) {
   public DictionaryEntries {
      values = List.copyOf(values);
   }

   /** Whether it lacks a field or a value: its dictionary cannot be read. */
   boolean isUnreadable() {
      return field == null || field.isBlank() || values.isEmpty();
   }
}
