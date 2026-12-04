package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * Values added at the end of a field's {@code enum} (E2.10, E1.15): the field
 * the traffic departs at and the values it gave, as JSON ({@code "SHIPPED"}).
 */
public record EnumExtension(DepartedField field, List<String> values) implements ContractEdit {
   public EnumExtension {
      values = List.copyOf(values);
      if (values.isEmpty()) {
         throw new IllegalArgumentException("An enumeration is extended by at least one value");
      }
   }
}
