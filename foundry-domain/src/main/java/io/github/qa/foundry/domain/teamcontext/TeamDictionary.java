package io.github.qa.foundry.domain.teamcontext;

import java.util.List;

/**
 * One dictionary of a team space (E1.1, PRD §10): its file name, and its
 * entries, the field it targets and its values as text, in file order. A
 * dictionary without field or without value is refused with
 * {@link DictionaryNotReadable}.
 */
public record TeamDictionary(DictionaryName name, DictionaryEntries entries) {
   public TeamDictionary {
      if (entries.isUnreadable()) {
         throw new DictionaryNotReadable(name);
      }
   }

   public TeamDictionary(DictionaryName name, String field, List<String> values) {
      this(name, new DictionaryEntries(field, values));
   }

   /** The name of the field it targets, as the file writes it. */
   public String field() {
      return entries.field();
   }

   /** Its values as text, in file order. */
   public List<String> values() {
      return entries.values();
   }
}
