package io.github.qa.foundry.application.feature.scenarioworkflows;

import io.github.qa.foundry.application.teamcontext.port.TeamMappings;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.GherkinMapping;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import java.util.ArrayList;
import java.util.List;

/**
 * The step patterns of the {@code .foundry/mappings.yaml} of Claire's team
 * (internal gateway, in-memory by policy); another team space has none. The
 * file-system reader is proven by the foundry-infrastructure tests and the
 * walking skeleton.
 */
public final class ClaireMappings implements TeamMappings {
   private final TeamSpaceId teamSpaceId;
   private final List<GherkinMapping> steps = new ArrayList<>();

   public ClaireMappings(TeamSpaceId teamSpaceId) {
      this.teamSpaceId = teamSpaceId;
   }

   void pattern(String pattern, String operation) {
      steps.add(new GherkinMapping(pattern, new OperationKey(operation)));
   }

   @Override
   public GherkinMappings gherkin(TeamSpaceId teamSpace) {
      return teamSpaceId.equals(teamSpace) ? new GherkinMappings(List.of(), steps) : GherkinMappings.none();
   }
}
