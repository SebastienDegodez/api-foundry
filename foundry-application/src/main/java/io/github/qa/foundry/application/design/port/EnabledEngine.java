package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * An AI engine the instance enables (E4.5): its provider, its model, the team
 * spaces it serves and its connection as the administrator reads it.
 */
public record EnabledEngine(AiProvider provider, String model, EnabledSpaces spaces, EngineConnection connection) {
   /** Whether it is the engine of this provider for this team space. */
   public boolean serves(AiProvider wanted, TeamSpaceId teamSpaceId) {
      return provider.equals(wanted) && spaces.admits(teamSpaceId);
   }
}
