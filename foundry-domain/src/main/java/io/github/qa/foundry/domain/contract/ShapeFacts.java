package io.github.qa.foundry.domain.contract;

import java.util.HashSet;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Set;

/**
 * The facts of a contract's shape, each once, in the order of the contract
 * (E1.14).
 */
public record ShapeFacts(List<ShapeFact> values) {
   public ShapeFacts {
      values = List.copyOf(new LinkedHashSet<>(values));
   }

   /** The facts of this shape the other one no longer holds, in this order. */
   public List<ShapeFact> missingFrom(ShapeFacts other) {
      Set<ShapeFact> held = new HashSet<>(other.values);
      return values.stream().filter(fact -> !held.contains(fact)).toList();
   }
}
