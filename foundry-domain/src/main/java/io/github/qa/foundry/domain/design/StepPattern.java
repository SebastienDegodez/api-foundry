package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.SequencedMap;

/**
 * A reusable step pattern in the Cucumber Expressions style:
 * {@code Claire commande un {name} taille {size}} (E1.3).
 */
public record StepPattern(String expression) {
   public StepPattern {
      if (expression == null || expression.isBlank()) {
         throw new IllegalArgumentException("A step pattern has an expression");
      }
   }

   /** The values a step captures by field name, if the whole step matches. */
   Optional<SequencedMap<String, String>> match(String step) {
      return Optional.empty();
   }
}
