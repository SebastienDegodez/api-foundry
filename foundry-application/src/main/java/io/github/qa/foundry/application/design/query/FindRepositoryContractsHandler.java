package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import java.util.List;

/**
 * Handles {@link FindRepositoryContracts} (E5.6): the files of the branch the
 * pattern matches, in the forge's order. A repository the team space may not
 * read finds none, like an empty one, so the answer never tells whether another
 * team's repository exists (§11 Isolation).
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
         return new FoundContracts(0, List.of());
      }
      List<String> contracts = files.filesOn(query.branch()).stream().filter(query.contractFiles()::matches).toList();
      return new FoundContracts(contracts.size(), contracts);
   }
}
