package io.github.qa.foundry.domain.teamcontext;

import java.util.List;

/**
 * One dictionary of a team space (E1.1, PRD §10): its file name, the field it
 * targets and its values as text, in file order. A dictionary without field or
 * without value is refused with {@link DictionaryNotReadable}.
 */
public record TeamDictionary(DictionaryName name, String field, List<String> values) {
   public TeamDictionary {
      if (field == null || field.isBlank() || values.isEmpty()) {
         throw new DictionaryNotReadable(name);
      }
      values = List.copyOf(values);
   }
}
