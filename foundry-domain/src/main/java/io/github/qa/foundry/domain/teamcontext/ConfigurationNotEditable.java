package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a revision of {@code .foundry/config.yaml} that Foundry would not
 * read back as intended (PRD §19, §10, E5.3): not one YAML document, or its
 * pull request language or its retention read otherwise than written. Nothing
 * is prepared; the team changes the file in its folder.
 */
public final class ConfigurationNotEditable extends RuntimeException {
   public ConfigurationNotEditable() {
      super("ConfigurationNotEditable");
   }
}
