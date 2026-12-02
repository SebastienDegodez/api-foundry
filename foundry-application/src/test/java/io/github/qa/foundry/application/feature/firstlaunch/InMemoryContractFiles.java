package io.github.qa.foundry.application.feature.firstlaunch;

import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/** The files of the branches of in-memory repositories, in forge order. */
final class InMemoryContractFiles implements RepositoryContractFiles {
   private final Map<RepositoryBranch, List<String>> files = new HashMap<>();

   void hold(RepositoryBranch branch, List<String> paths) {
      files.put(branch, List.copyOf(paths));
   }

   @Override
   public List<String> filesOn(RepositoryBranch branch) {
      return files.getOrDefault(branch, List.of());
   }
}
