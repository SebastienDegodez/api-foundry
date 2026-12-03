package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.teamcontext.api.DeclaredContractFiles;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFiles;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.design.ContractPath;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.Optional;

/**
 * Handles {@link RetrieveTeamContract}: the contract Microcks holds for that
 * API when Microcks still names it with that artifact; or the file at that path
 * on the branch {@value ListTeamContractsHandler#MAIN} of the team's
 * repository, when an administrator bound that repository to the team space and
 * the team's contract pattern matches the path (§11 Isolation, deny by
 * default); with the team spaces its API belongs to ({@link ApiOwnership}).
 * None when the source no longer holds it or does not answer. Reads only.
 */
public final class RetrieveTeamContractHandler {
   private final ApiOwnership ownership;
   private final MicrocksContracts microcks;
   private final RetrieveDeclaredContractFilesHandler declaredFiles;
   private final RepositoryDeclaration declaration;
   private final RepositoryContracts repositories;

   public RetrieveTeamContractHandler(ApiOwnership ownership, MicrocksContracts microcks,
         RetrieveDeclaredContractFilesHandler declaredFiles, RepositoryDeclaration declaration,
         RepositoryContracts repositories) {
      this.ownership = ownership;
      this.microcks = microcks;
      this.declaredFiles = declaredFiles;
      this.declaration = declaration;
      this.repositories = repositories;
   }

   public Optional<LocatedTeamContract> handle(RetrieveTeamContract query) {
      if (TeamContract.MICROCKS.equals(query.source())) {
         return inMicrocks(query);
      }
      if (TeamContract.GIT.equals(query.source())) {
         return inRepository(query);
      }
      return Optional.empty();
   }

   private Optional<LocatedTeamContract> inMicrocks(RetrieveTeamContract query) {
      try {
         return microcks.contractOf(query.api()).filter(document -> document.name().equals(query.artifact()))
               .map(document -> new LocatedTeamContract(new TeamContract(TeamContract.MICROCKS, document.name(),
                     document.content(), ownership.ofImported(query.api())), Optional.empty()));
      } catch (MicrocksUnavailable | ContractNotSupported | ImportedApiNotFound unreadable) {
         return Optional.empty();
      }
   }

   private Optional<LocatedTeamContract> inRepository(RetrieveTeamContract query) {
      return declaredFiles.handle(new RetrieveDeclaredContractFiles(query.teamSpaceId()))
            .filter(declared -> declaration.mayRead(query.teamSpaceId(), declared.repository()))
            .filter(declared -> declared.files().matches(query.artifact()))
            .flatMap(declared -> read(declared, query.artifact()));
   }

   private Optional<LocatedTeamContract> read(DeclaredContractFiles declared, String path) {
      RepositoryBranch branch = new RepositoryBranch(declared.repository(),
            new BranchName(ListTeamContractsHandler.MAIN));
      try {
         return repositories.contractAt(new ContractLocation(branch, new ContractPath(path)))
               .map(document -> new LocatedTeamContract(new TeamContract(TeamContract.GIT, path, document.content(),
                     ownership.ofRepository(declared.repository())), Optional.of(branch)));
      } catch (RepositoryUnavailable unavailable) {
         return Optional.empty();
      }
   }
}
