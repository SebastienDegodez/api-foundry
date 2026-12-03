package io.github.qa.foundry.domain.design;

/**
 * Refusal of a text that is not a path pattern: a {@code /} first, each
 * parameter written {@code {name}}, its name valid and used once (E2.12). Names
 * the text refused.
 */
public final class PathPatternInvalid extends RuntimeException {
   private final String text;

   public PathPatternInvalid(String text) {
      super("PathPatternInvalid");
      this.text = text;
   }

   public String text() {
      return text;
   }
}
