package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.teamcontext.api.DeclaredContractFiles;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFiles;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.design.ContractPath;
import io.github.qa.foundry.domain.shared.ApiOwner;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Handles {@link ListTeamContracts}: every REST API Microcks imported, then the
 * files of the team's repository, on its branch {@value #MAIN}, that the
 * pattern of its first launch matches (E1.1, E1.9), each with the team spaces
 * it belongs to ({@link ApiOwnership}). Every team reads every API: whoever
 * changes or audits one filters on its owner. Reads only. A repository an
 * administrator did not bind to the team space is never asked: it reads as no
 * git contract (§11 Isolation). A source that does not answer is reported
 * unreached; the other is still read.
 */
public final class ListTeamContractsHandler {
   static final String MAIN = "main";

   private final ApiOwnership ownership;
   private final MicrocksContracts microcks;
   private final RetrieveDeclaredContractFilesHandler declaredFiles;
   private final RepositoryDeclaration declaration;
   private final RepositoryContractFiles files;
   private final RepositoryContracts repositories;

   public ListTeamContractsHandler(ApiOwnership ownership, MicrocksContracts microcks,
         RetrieveDeclaredContractFilesHandler declaredFiles, RepositoryDeclaration declaration,
         RepositoryContractFiles files, RepositoryContracts repositories) {
      this.ownership = ownership;
      this.microcks = microcks;
      this.declaredFiles = declaredFiles;
      this.declaration = declaration;
      this.files = files;
      this.repositories = repositories;
   }

   public TeamContracts handle(ListTeamContracts query) {
      List<TeamContract> contracts = new ArrayList<>();
      List<String> unreached = new ArrayList<>();
      try {
         contracts.addAll(inMicrocks());
      } catch (MicrocksUnavailable unavailable) {
         unreached.add(TeamContract.MICROCKS);
      }
      Optional<RepositoryName> read = Optional.empty();
      try {
         Optional<DeclaredContractFiles> declared = readable(query.teamSpaceId());
         contracts.addAll(declared.stream().flatMap(this::contractFiles).toList());
         read = declared.map(DeclaredContractFiles::repository);
      } catch (RepositoryUnavailable unavailable) {
         unreached.add(TeamContract.GIT);
      }
      return new TeamContracts(contracts, unreached, read);
   }

   private List<TeamContract> inMicrocks() {
      return ownership.imported().stream().flatMap(this::importedContract).toList();
   }

   private Stream<TeamContract> importedContract(OwnedApi api) {
      try {
         return microcks.contractOf(api.api()).stream().map(
               document -> new TeamContract(TeamContract.MICROCKS, document.name(), document.content(), api.owner()));
      } catch (ContractNotSupported notOpenApi) {
         return Stream.empty();
      }
   }

   /** The team's declared repository, when the team space may read it. */
   private Optional<DeclaredContractFiles> readable(TeamSpaceId teamSpaceId) {
      return declaredFiles.handle(new RetrieveDeclaredContractFiles(teamSpaceId))
            .filter(declared -> declaration.mayRead(teamSpaceId, declared.repository()));
   }

   private Stream<TeamContract> contractFiles(DeclaredContractFiles declared) {
      RepositoryBranch branch = new RepositoryBranch(declared.repository(), new BranchName(MAIN));
      return files.filesOn(branch).map(RepositoryFiles::paths).orElseGet(List::of).stream()
            .filter(declared.files()::matches)
            .flatMap(path -> read(new ContractLocation(branch, new ContractPath(path)),
                  ownership.ofRepository(declared.repository())).stream());
   }

   private Optional<TeamContract> read(ContractLocation location, ApiOwner owner) {
      return repositories.contractAt(location)
            .map(document -> new TeamContract(TeamContract.GIT, location.path().value(), document.content(), owner));
   }
}
