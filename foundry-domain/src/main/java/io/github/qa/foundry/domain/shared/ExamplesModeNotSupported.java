package io.github.qa.foundry.domain.shared;

/**
 * Refusal of a configuration whose examples mode is neither
 * {@code required-only} nor {@code complete} (E1.16); the entry point picks the
 * message.
 */
public final class ExamplesModeNotSupported extends RuntimeException {
   private final String mode;

   public ExamplesModeNotSupported(String mode) {
      super("ExamplesModeNotSupported");
      this.mode = mode;
   }

   public String mode() {
      return mode;
   }
}
