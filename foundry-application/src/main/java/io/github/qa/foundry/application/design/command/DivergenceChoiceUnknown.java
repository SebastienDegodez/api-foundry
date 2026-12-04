package io.github.qa.foundry.application.design.command;

/**
 * Refusal of a divergence decision whose choice is none of
 * {@code contract-outdated}, {@code implementation-suspect} and
 * {@code rule-ignored} (E2.10). Names no text it was given.
 */
public final class DivergenceChoiceUnknown extends RuntimeException {
   public DivergenceChoiceUnknown() {
      super("DivergenceChoiceUnknown");
   }
}
