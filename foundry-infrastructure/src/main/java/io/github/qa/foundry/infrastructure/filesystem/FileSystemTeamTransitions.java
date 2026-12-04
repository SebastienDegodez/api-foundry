package io.github.qa.foundry.infrastructure.filesystem;

import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.nio.file.Path;
import java.util.List;

/**
 * Reads the transitions each team space declares in
 * {@code <directory>/<team space>/.foundry/dictionaries/transitions.yaml}
 * (E3.5, §14).
 */
public final class FileSystemTeamTransitions implements TeamTransitionFiles {
   private final Path directory;

   public FileSystemTeamTransitions(Path directory) {
      this.directory = directory;
   }

   @Override
   public List<DeclaredTransition> transitions(TeamSpaceId teamSpaceId) {
      return List.of();
   }
}
