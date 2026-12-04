package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * Where a field sits in a part of a call: its location ({@code body},
 * {@code query}, {@code path}, {@code header}, {@code status}) and its names,
 * from the body's root down to it ({@code customer}, {@code email}) or the one
 * name of a parameter or header (E2.9).
 */
public record FieldTrail(String location, List<String> names) {
   public FieldTrail {
      names = List.copyOf(names);
   }

   /** The names written with {@code .} between them. */
   public String text() {
      return String.join(".", names);
   }
}
