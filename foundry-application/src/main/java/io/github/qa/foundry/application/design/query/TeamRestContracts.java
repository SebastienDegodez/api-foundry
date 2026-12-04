package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.api.ListTeamContracts;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.TeamContract;
import io.github.qa.foundry.application.design.api.TeamContracts;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.shared.ApiOwner;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;

/**
 * The contracts of a team space ({@code ListTeamContracts}) read as REST
 * contracts, those of its bound repository first; a contract Foundry cannot
 * read is left out. Reads only.
 */
final class TeamRestContracts {
   private final ListTeamContractsHandler teamContracts;
   private final ContractReader contractReader;

   TeamRestContracts(ListTeamContractsHandler teamContracts, ContractReader contractReader) {
      this.teamContracts = teamContracts;
      this.contractReader = contractReader;
   }

   /** The contracts read, git first, and the sources that did not answer. */
   Read of(TeamSpaceId teamSpaceId) {
      TeamContracts contracts = teamContracts.handle(new ListTeamContracts(teamSpaceId));
      return new Read(contracts.contracts().stream()
            .sorted(Comparator.comparing(contract -> !ApiTrafficCandidates.GIT.equals(contract.source())))
            .flatMap(contract -> read(contract).stream()).toList(), contracts.unreached());
   }

   private Optional<ReadContract> read(TeamContract contract) {
      ContractDocument document = new ContractDocument(contract.artifact(), contract.content());
      try {
         return Optional
               .of(new ReadContract(contract.source(), contract.owner(), document, contractReader.read(document)));
      } catch (RuntimeException unreadable) {
         return Optional.empty();
      }
   }

   /** The contracts read and the sources that did not answer. */
   record Read(List<ReadContract> contracts, List<String> unreached) {
      List<RestContract> restContracts() {
         return contracts.stream().map(ReadContract::contract).toList();
      }
   }

   /** One contract read: its source, owner, document and REST contract. */
   record ReadContract(String source, ApiOwner owner, ContractDocument document, RestContract contract) {
   }
}
