package io.github.qa.foundry.domain.design;

/**
 * One class of observed calls (E2.16): its candidate example, the first call of
 * the class, and how many calls it stands for.
 */
public record ObservedCase(Example candidate, CallCount calls) {
   ObservedCase counted() {
      return new ObservedCase(candidate, calls.plusOne());
   }
}
