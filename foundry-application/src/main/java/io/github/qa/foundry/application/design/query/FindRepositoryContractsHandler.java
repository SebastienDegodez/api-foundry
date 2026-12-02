package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.domain.shared.RepositoryNotReached;
import java.util.List;

/**
 * Handles {@link FindRepositoryContracts} (E5.6): the files of the branch the
 * pattern matches, in the forge's order. A repository outside the team space's
 * binding is refused with {@link RepositoryNotReached} before the forge is
 * asked, exactly as one the forge does not reach, so the answer never tells
 * whether another team's repository exists (§11 Isolation).
 */
public final class FindRepositoryContractsHandler {
   private final RepositoryContractFiles files;
   private final RepositoryDeclaration declaration;

   public FindRepositoryContractsHandler(RepositoryContractFiles files, RepositoryDeclaration declaration) {
      this.files = files;
      this.declaration = declaration;
   }

   public FoundContracts handle(FindRepositoryContracts query) {
      if (!declaration.mayRead(query.teamSpaceId(), query.branch().repository())) {
         throw new RepositoryNotReached(query.branch().repository());
      }
      RepositoryFiles listed = files.filesOn(query.branch())
            .orElseThrow(() -> new RepositoryNotReached(query.branch().repository()));
      List<String> contracts = listed.paths().stream().filter(query.contractFiles()::matches).toList();
      return new FoundContracts(contracts.size(), contracts, listed.truncated());
   }
}
