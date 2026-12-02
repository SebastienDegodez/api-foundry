package io.github.qa.foundry.cli;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.nio.file.Path;

/**
 * The folder of the team space the generation runs in, holding its
 * {@code .foundry/} (PRD §10): its name is the team space
 * ({@code payments-team}), its parent the directory of the team spaces.
 */
record TeamSpaceFolder(Path directory, TeamSpaceId teamSpace) {
   static TeamSpaceFolder of(Path folder) {
      Path absolute = folder.toAbsolutePath().normalize();
      String name = String.valueOf(absolute.getFileName());
      if (absolute.getParent() == null || !TeamSpaceId.isTeamSpace(name)) {
         throw new UsageRefused("usage.team-space", absolute);
      }
      return new TeamSpaceFolder(absolute.getParent(), new TeamSpaceId(name));
   }
}
