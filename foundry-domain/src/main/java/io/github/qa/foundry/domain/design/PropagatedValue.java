package io.github.qa.foundry.domain.design;

/**
 * A parameter of a step and the value an earlier step's example gives it (E3.4,
 * E3.8): the identifier one step creates is the one the next ones consume.
 */
public record PropagatedValue(String parameter, PropagatedSource source) {
   public String value() {
      return source.value();
   }
}
