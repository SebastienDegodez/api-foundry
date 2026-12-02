package io.github.qa.foundry.application.feature.firstlaunch;

import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/** The files of the branches of in-memory repositories, in forge order. */
final class InMemoryContractFiles implements RepositoryContractFiles {
   private final Map<RepositoryBranch, List<String>> files = new HashMap<>();

   void hold(RepositoryBranch branch, List<String> paths) {
      files.put(branch, List.copyOf(paths));
   }

   @Override
   public Optional<RepositoryFiles> filesOn(RepositoryBranch branch) {
      return Optional.ofNullable(files.get(branch)).map(paths -> new RepositoryFiles(paths, false));
   }
}
