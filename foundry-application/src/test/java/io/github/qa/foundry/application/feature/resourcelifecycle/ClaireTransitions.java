package io.github.qa.foundry.application.feature.resourcelifecycle;

import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;

/**
 * The transitions of the {@code .foundry/dictionaries/transitions.yaml} of
 * Claire's team (internal gateway, in-memory by policy); another team space has
 * none. The file-system reader is proven by the foundry-infrastructure tests
 * and the foundry-app tests.
 */
final class ClaireTransitions implements TeamTransitionFiles {
   private final TeamSpaceId teamSpaceId;
   private final List<DeclaredTransition> transitions = new ArrayList<>();

   ClaireTransitions(TeamSpaceId teamSpaceId) {
      this.teamSpaceId = teamSpaceId;
   }

   void declare(String field, String from, String to) {
      transitions.add(new DeclaredTransition(field, from, to));
   }

   @Override
   public List<DeclaredTransition> transitions(TeamSpaceId teamSpace) {
      return teamSpaceId.equals(teamSpace) ? List.copyOf(transitions) : List.of();
   }
}
