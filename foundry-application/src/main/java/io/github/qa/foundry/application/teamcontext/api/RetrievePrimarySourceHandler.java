package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamContractSources;
import io.github.qa.foundry.domain.shared.PrimarySource;

/**
 * Handles {@link RetrievePrimarySource} from the team space's own
 * {@code .foundry/config.yaml}: the repository unless it designates Microcks.
 */
public final class RetrievePrimarySourceHandler {
   private final TeamContractSources sources;

   public RetrievePrimarySourceHandler(TeamContractSources sources) {
      this.sources = sources;
   }

   public PrimarySource handle(RetrievePrimarySource query) {
      return sources.primarySource(query.teamSpaceId());
   }
}
