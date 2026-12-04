package io.github.qa.foundry.infrastructure.filesystem;

import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.nio.file.Path;
import java.util.List;

/**
 * Reads the links each team space declares in
 * {@code <directory>/<team space>/.foundry/dictionaries/links.yaml} (E3.4).
 */
public final class FileSystemTeamLinks implements TeamLinkFiles {
   private final Path directory;

   public FileSystemTeamLinks(Path directory) {
      this.directory = directory;
   }

   @Override
   public List<DeclaredLink> links(TeamSpaceId teamSpaceId) {
      return List.of();
   }
}
