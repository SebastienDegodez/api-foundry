package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.stream.Collectors;

/**
 * Names that read the same words but are spelt differently ({@code orderId} /
 * {@code order_id}), each at its first use (E1.9).
 */
public record NamingConflict(List<PropertyName> spellings) {
   private static final String SEPARATOR = " / ";

   public NamingConflict {
      spellings = List.copyOf(spellings);
   }

   /** The spellings in contract order, joined: {@code orderId / order_id}. */
   public String joined() {
      return spellings.stream().map(PropertyName::spelling).collect(Collectors.joining(SEPARATOR));
   }

   /** The first use of each spelling. */
   public Locations locations() {
      return new Locations(spellings.stream().map(PropertyName::location).toList());
   }
}
