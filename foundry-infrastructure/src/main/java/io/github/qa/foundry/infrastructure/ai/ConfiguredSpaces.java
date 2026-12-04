package io.github.qa.foundry.infrastructure.ai;

import io.github.qa.foundry.domain.shared.EnabledSpaces;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Arrays;
import java.util.List;

/**
 * The team spaces an AI provider serves, as an instance setting writes them
 * (E4.5): {@code *} for every team space, or team spaces separated by commas
 * ({@code payments-team, claims-team}). An empty setting serves no team space.
 */
public final class ConfiguredSpaces {
   private static final String EVERY = "*";

   private ConfiguredSpaces() {
   }

   /**
    * The team spaces this setting names; an entry that is not a team space stops
    * the start, naming the setting.
    */
   public static EnabledSpaces of(String setting, String text) {
      String written = text == null ? "" : text.strip();
      if (EVERY.equals(written)) {
         return EnabledSpaces.every();
      }
      List<String> entries = Arrays.stream(written.split(",")).map(String::strip).filter(entry -> !entry.isEmpty())
            .toList();
      entries.stream().filter(entry -> !TeamSpaceId.isTeamSpace(entry)).findFirst().ifPresent(entry -> {
         throw new IllegalArgumentException(
               setting + " names " + entry + ", which is not a team space: * or team spaces separated by commas");
      });
      return EnabledSpaces.only(entries.stream().distinct().map(TeamSpaceId::new).toList());
   }
}
