package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a threshold edit when the team space has no
 * {@code .foundry/config.yaml} of its own to revise (E5.3, §11 Isolation):
 * none, one that is not UTF-8 text, or one whose real path leaves the team
 * space. A revision of an empty text would replace the whole file.
 */
public final class ConfigurationNotFound extends RuntimeException {
   public ConfigurationNotFound() {
      super("ConfigurationNotFound");
   }
}
