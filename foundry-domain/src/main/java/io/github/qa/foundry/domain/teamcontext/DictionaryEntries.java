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

   /**
    * The entries of the dictionary of that name; refused with
    * {@link DictionaryNotReadable} without field or without value.
    */
   static DictionaryEntries readable(DictionaryName name, String field, List<String> values) {
      requireReadable(name, field, values);
      return new DictionaryEntries(field, values);
   }

   /**
    * Refuses, with {@link DictionaryNotReadable}, entries without field or without
    * value.
    */
   void requireReadable(DictionaryName name) {
      requireReadable(name, field, values);
   }

   private static void requireReadable(DictionaryName name, String field, List<String> values) {
      if (field == null || field.isBlank() || values.isEmpty()) {
         throw new DictionaryNotReadable(name);
      }
   }
}
