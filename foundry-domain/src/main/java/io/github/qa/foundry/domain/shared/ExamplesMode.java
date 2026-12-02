package io.github.qa.foundry.domain.shared;

import java.util.Arrays;

/**
 * Whether a generation writes required-only or complete examples (E1.16).
 * Shared kernel: Team context reads it from the team configuration (key
 * {@code examples}), Test design applies it.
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

   /**
    * The mode a configuration names, {@code complete} when it names none; refused
    * with {@link ExamplesModeNotSupported} when it names another.
    */
   public static ExamplesMode configured(String text) {
      if (text == null) {
         return COMPLETE;
      }
      return Arrays.stream(values()).filter(mode -> mode.text.equals(text)).findFirst()
            .orElseThrow(() -> new ExamplesModeNotSupported(text));
   }
}
