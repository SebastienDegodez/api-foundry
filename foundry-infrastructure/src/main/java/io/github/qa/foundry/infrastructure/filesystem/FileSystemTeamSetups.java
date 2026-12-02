package io.github.qa.foundry.infrastructure.filesystem;

import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.nio.file.Path;
import java.util.Optional;

/**
 * The first launch of each team space in its {@code .foundry/config.yaml} under
 * one directory (E5.6).
 */
public final class FileSystemTeamSetups implements TeamSetups {
   private final Path directory;

   public FileSystemTeamSetups(Path directory) {
      this.directory = directory;
   }

   @Override
   public SetupState state(TeamSpaceId teamSpaceId) {
      return SetupState.CONFIGURED_IN_REPOSITORY;
   }

   @Override
   public Optional<TeamSetup> setup(TeamSpaceId teamSpaceId) {
      return Optional.empty();
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, TeamSetup setup) {
      // Skeleton: recorded in DELIVER.
   }
}
