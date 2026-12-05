package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.query.RetrieveRepositoryContract;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContractHandler;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwner;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.Optional;

/**
 * Handles {@link ProposeRepositoryContractExamples} (E1.1) under the API
 * ownership rule: the contract is read as the team may read it
 * ({@link RetrieveRepositoryContractHandler}: a repository its settings do not
 * list is refused as absent), then a repository an administrator bound to
 * another team is refused with {@code RepositoryOwnedByAnotherTeam}, whatever
 * the team's own settings list; the examples are proposed otherwise
 * ({@link ProposeContractExamplesHandler}, which also checks the owner Microcks
 * gives the API).
 */
public final class ProposeRepositoryContractExamplesHandler {
   private final IdentifyRepositoryOwnerHandler owners;
   private final RetrieveRepositoryContractHandler contracts;
   private final ProposeContractExamplesHandler proposeExamples;

   public ProposeRepositoryContractExamplesHandler(IdentifyRepositoryOwnerHandler owners,
         RetrieveRepositoryContractHandler contracts, ProposeContractExamplesHandler proposeExamples) {
      this.owners = owners;
      this.contracts = contracts;
      this.proposeExamples = proposeExamples;
   }

   public void handle(ProposeRepositoryContractExamples command) {
      ContractDocument contract = contracts
            .handle(new RetrieveRepositoryContract(command.teamSpaceId(), command.location()));
      RepositoryName repository = command.location().branch().repository();
      owners.handle(new IdentifyRepositoryOwner(Optional.of(repository))).requireChangeBy(command.teamSpaceId(),
            repository);
      proposeExamples.handle(new GenerateExamples(command.proposalId(), command.teamSpaceId(), contract,
            command.techniques(), command.aiRegeneration()));
   }
}
