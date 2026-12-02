package io.github.qa.foundry.infrastructure.filesystem;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;

/**
 * Reads each team space's {@code .foundry/} folder under one directory:
 * {@code <directory>/<team space>/.foundry/}.
 */
public final class FileSystemTeamFolder implements TeamFolder {
   private final Path directory;

   public FileSystemTeamFolder(Path directory) {
      this.directory = directory;
   }

   @Override
   public TeamConfiguration configuration(TeamSpaceId teamSpaceId) {
      return new TeamConfiguration(Optional.empty(), new PrLanguage(""));
   }

   @Override
   public List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId) {
      return List.of();
   }
}
