package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamTrafficMappings;

/**
 * Handles {@link RetrieveTrafficMappings} from the team space's own
 * {@code .foundry/mappings.yaml}.
 */
public final class RetrieveTrafficMappingsHandler {
   private final TeamTrafficMappings teamMappings;

   public RetrieveTrafficMappingsHandler(TeamTrafficMappings teamMappings) {
      this.teamMappings = teamMappings;
   }

   public MappedFlows handle(RetrieveTrafficMappings query) {
      return new MappedFlows(teamMappings.traffic(query.teamSpaceId()).values().stream()
            .map(mapping -> new MappedFlows.MappedFlow(mapping.service(), mapping.api().name().value(),
                  mapping.api().version().value()))
            .toList());
   }
}
