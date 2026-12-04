package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * A property of a success body and the values its schema enumerates:
 * {@code status} and {@code CREATED}, {@code PAID}, {@code CANCELLED}.
 */
public record EnumeratedField(String name, List<String> values) {
   public EnumeratedField {
      values = List.copyOf(values);
   }
}
