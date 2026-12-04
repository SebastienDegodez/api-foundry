package io.github.qa.foundry.domain.design;

import java.util.List;

/** The top-level properties of a success body the contract enumerates. */
public record EnumeratedFields(List<EnumeratedField> fields) {
   public EnumeratedFields {
      fields = List.copyOf(fields);
   }
}
