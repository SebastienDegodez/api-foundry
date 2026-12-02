package io.github.qa.foundry.application.teamcontext.api;

import java.util.List;

/**
 * Published record: one dictionary of the team space, its file name, the field
 * it targets and its values as text, in file order (E1.1).
 */
public record DictionaryValues(String name, String field, List<String> values) {
   public DictionaryValues {
      values = List.copyOf(values);
   }
}
