package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamMappings;
import io.github.qa.foundry.domain.teamcontext.GherkinMapping;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import java.util.List;

/**
 * Handles {@link RetrieveGherkinMappings} from the team space's own
 * {@code .foundry/mappings.yaml}.
 */
public final class RetrieveGherkinMappingsHandler {
   private final TeamMappings teamMappings;

   public RetrieveGherkinMappingsHandler(TeamMappings teamMappings) {
      this.teamMappings = teamMappings;
   }

   public MappedScenarios handle(RetrieveGherkinMappings query) {
      GherkinMappings mappings = teamMappings.gherkin(query.teamSpaceId());
      return new MappedScenarios(published(mappings.scenarios()), published(mappings.steps()));
   }

   private static List<MappedScenarios.Mapping> published(List<GherkinMapping> mappings) {
      return mappings.stream().map(mapping -> new MappedScenarios.Mapping(mapping.source(), mapping.operation()))
            .toList();
   }
}
