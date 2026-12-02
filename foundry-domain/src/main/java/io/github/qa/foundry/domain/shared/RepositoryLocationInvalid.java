package io.github.qa.foundry.domain.shared;

/**
 * Refusal: a text that names no repository, branch or file path git and the
 * forge accept (E1.1, E1.5). Carries the text refused.
 */
public final class RepositoryLocationInvalid extends RuntimeException {
   private final String text;

   public RepositoryLocationInvalid(String text) {
      super("RepositoryLocationInvalid");
      this.text = text;
   }

   public String text() {
      return text;
   }
}
