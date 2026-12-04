package io.github.qa.foundry.domain.shared;

import java.util.Optional;
import java.util.regex.Pattern;

/**
 * An AI provider an instance enables and a team space chooses:
 * {@code copilot-cli} (E4.5). Lower-case letters, digits and {@code -},
 * starting with a letter or a digit, at most 40 characters.
 */
public record AiProvider(String identifier) {
   private static final Pattern IDENTIFIER = Pattern.compile("[a-z0-9][a-z0-9-]{0,39}");
   private static final String NONE = "none";

   public AiProvider {
      if (identifier == null || !IDENTIFIER.matcher(identifier).matches()) {
         throw new IllegalArgumentException("Not an AI provider name: lower-case letters, digits and -, at most 40");
      }
   }

   /**
    * The provider this text names; none for {@code none}, a missing text or any
    * text that is not a provider name: the team space then allows no AI.
    */
   public static Optional<AiProvider> named(String text) {
      return Optional.ofNullable(text).filter(name -> IDENTIFIER.matcher(name).matches())
            .filter(name -> !NONE.equals(name)).map(AiProvider::new);
   }
}
