package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * The places one finding points to, in contract order (E1.9, E1.19): at least
 * one.
 */
public record Locations(List<Location> values) {
   public Locations {
      values = List.copyOf(values);
      if (values.isEmpty()) {
         throw new IllegalArgumentException("A finding points to at least one place");
      }
   }

   public static Locations of(Location location) {
      return new Locations(List.of(location));
   }
}
