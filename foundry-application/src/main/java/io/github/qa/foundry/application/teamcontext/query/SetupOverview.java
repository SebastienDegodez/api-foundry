package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.Optional;

/**
 * Read Model of a team space's first launch (E5.6): whether it is still to run,
 * the choices it recorded (absent ones are null), the forge of its repository
 * ({@code github}, {@code azure-devops}), whether the space works without
 * Microcks (the banner « Working without Microcks »), whether its delivery
 * needs the GitHub App, and its AI, always {@value #NO_AI}.
 */
public record SetupOverview(String teamSpace, boolean firstLaunch, String forge, String repository,
      String contractFiles, String delivery, String microcksUrl, boolean withoutMicrocks, boolean gitHubAppRequired,
      String ai) {
   static final String NO_AI = "none";

   /** The overview of a team space in this state, with the choices it recorded. */
   public static SetupOverview of(TeamSpaceId teamSpaceId, SetupState state, Optional<TeamSetup> setup) {
      return setup.map(chosen -> chosen(teamSpaceId, state, chosen))
            .orElseGet(() -> new SetupOverview(teamSpaceId.value(), state.firstLaunch(), null, null, null, null, null,
                  false, false, NO_AI));
   }

   private static SetupOverview chosen(TeamSpaceId teamSpaceId, SetupState state, TeamSetup setup) {
      return new SetupOverview(teamSpaceId.value(), state.firstLaunch(),
            setup.contracts().repository().forge().identifier(), setup.contracts().repository().value(),
            setup.contracts().files().value(), setup.delivery().channel().identifier(),
            setup.delivery().microcks().map(link -> link.address().toString()).orElse(null), setup.withoutMicrocks(),
            setup.requiresGitHubApp(), NO_AI);
   }
}
