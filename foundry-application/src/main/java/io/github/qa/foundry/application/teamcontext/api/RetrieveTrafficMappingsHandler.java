package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamTrafficMappings;
import java.util.List;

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
      return new MappedFlows(List.of());
   }
}
