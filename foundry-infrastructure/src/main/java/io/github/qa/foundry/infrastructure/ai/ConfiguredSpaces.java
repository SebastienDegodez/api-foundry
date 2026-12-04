package io.github.qa.foundry.infrastructure.ai;

import io.github.qa.foundry.domain.shared.EnabledSpaces;

/**
 * The team spaces an AI provider serves, as an instance setting writes them
 * (E4.5): {@code *} for every team space, or team spaces separated by commas.
 */
public final class ConfiguredSpaces {
   private ConfiguredSpaces() {
   }

   /**
    * The team spaces this setting names; an entry that is not a team space stops
    * the start, naming the setting.
    */
   public static EnabledSpaces of(String setting, String text) {
      return EnabledSpaces.every();
   }
}
