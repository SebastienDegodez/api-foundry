package io.github.qa.foundry.application.feature.gherkintraceability;

import io.github.qa.foundry.application.teamcontext.port.TeamMappings;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.GherkinMapping;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import java.util.ArrayList;
import java.util.List;

/**
 * In-memory {@code .foundry/mappings.yaml} of one team space (internal gateway,
 * in-memory by policy). The file-system reader is proven by the foundry-app
 * integration tests.
 */
final class InMemoryTeamMappings implements TeamMappings {
   private final TeamSpaceId teamSpaceId;
   private final List<GherkinMapping> scenarios = new ArrayList<>();
   private final List<GherkinMapping> steps = new ArrayList<>();

   InMemoryTeamMappings(TeamSpaceId teamSpaceId) {
      this.teamSpaceId = teamSpaceId;
   }

   void reference(String reference, OperationKey operation) {
      scenarios.add(new GherkinMapping(reference, operation));
   }

   void pattern(String pattern, OperationKey operation) {
      steps.add(new GherkinMapping(pattern, operation));
   }

   @Override
   public GherkinMappings gherkin(TeamSpaceId teamSpace) {
      return teamSpaceId.equals(teamSpace) ? new GherkinMappings(scenarios, steps) : GherkinMappings.none();
   }
}
