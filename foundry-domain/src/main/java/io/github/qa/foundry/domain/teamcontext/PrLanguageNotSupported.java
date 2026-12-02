package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a configuration whose PR language is neither {@code fr} nor
 * {@code en} (PRD §11 Languages); the entry point picks the message.
 */
public final class PrLanguageNotSupported extends RuntimeException {
   private final String language;

   public PrLanguageNotSupported(String language) {
      super("PrLanguageNotSupported");
      this.language = language;
   }

   public String language() {
      return language;
   }
}
