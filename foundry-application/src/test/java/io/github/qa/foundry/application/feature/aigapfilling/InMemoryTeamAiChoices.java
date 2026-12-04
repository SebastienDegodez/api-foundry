package io.github.qa.foundry.application.feature.aigapfilling;

import io.github.qa.foundry.application.teamcontext.port.TeamAiChoices;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * The AI each team space chose, in memory (internal gateway, in-memory by
 * policy); the key {@code ai} of {@code config.yaml} is proven by
 * FileSystemTeamFolderTest.
 */
public final class InMemoryTeamAiChoices implements TeamAiChoices {
   private final Map<TeamSpaceId, AiProvider> choices = new HashMap<>();

   /** The team space names this provider under the key ai of its config.yaml. */
   public void choose(TeamSpaceId teamSpaceId, AiProvider provider) {
      choices.put(teamSpaceId, provider);
   }

   @Override
   public Optional<AiProvider> aiProviderOf(TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(choices.get(teamSpaceId));
   }
}
