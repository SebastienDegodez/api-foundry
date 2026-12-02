package io.github.qa.foundry.domain.shared;

/**
 * Whether a generation writes required-only or complete examples (E1.16).
 * Shared kernel: Team context reads it from the team configuration, Test design
 * applies it.
 */
public enum ExamplesMode {
   REQUIRED_ONLY("required-only"), COMPLETE("complete");

   private final String text;

   ExamplesMode(String text) {
      this.text = text;
   }

   /** The mode as the configuration writes it. */
   public String text() {
      return text;
   }
}
