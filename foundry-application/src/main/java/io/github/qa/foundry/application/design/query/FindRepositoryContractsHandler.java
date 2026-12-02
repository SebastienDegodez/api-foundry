package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import java.util.List;

/** Handles {@link FindRepositoryContracts} (E5.6, §11 Isolation). */
public final class FindRepositoryContractsHandler {
   private final RepositoryContractFiles files;
   private final RepositoryDeclaration declaration;

   public FindRepositoryContractsHandler(RepositoryContractFiles files, RepositoryDeclaration declaration) {
      this.files = files;
      this.declaration = declaration;
   }

   public FoundContracts handle(FindRepositoryContracts query) {
      return new FoundContracts(0, List.of());
   }
}
