package io.github.qa.foundry.domain.shared;

import java.util.Optional;

/**
 * An AI provider an instance enables and a team space chooses:
 * {@code copilot-cli} (E4.5).
 */
public record AiProvider(String identifier) {
   /** The provider this text names; none for any other text. */
   public static Optional<AiProvider> named(String text) {
      return Optional.empty();
   }
}
