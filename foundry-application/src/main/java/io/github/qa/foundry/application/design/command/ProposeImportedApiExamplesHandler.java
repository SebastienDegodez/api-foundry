package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;

/**
 * Handles {@link ProposeImportedApiExamples}: only a team the API's owner
 * admits proposes its examples, its own team or any team for a common API
 * ({@code ApiOwnedByAnotherTeam} otherwise, API ownership rule); its contract
 * is then read from Microcks and generated from like an uploaded file (E1.1).
 * {@code ImportedApiNotFound} when Microcks holds no such API.
 */
public final class ProposeImportedApiExamplesHandler {
   private final ApiOwnership ownership;
   private final RetrieveImportedContractHandler contracts;
   private final GenerateExamplesHandler generateExamples;

   public ProposeImportedApiExamplesHandler(ApiOwnership ownership, RetrieveImportedContractHandler contracts,
         GenerateExamplesHandler generateExamples) {
      this.ownership = ownership;
      this.contracts = contracts;
      this.generateExamples = generateExamples;
   }

   public void handle(ProposeImportedApiExamples command) {
      ownership.ofImported(command.api()).requireChangeBy(command.teamSpaceId(), command.api());
      generateExamples.handle(new GenerateExamples(command.proposalId(), command.teamSpaceId(),
            contracts.handle(new RetrieveImportedContract(command.api())), command.techniques(),
            command.aiRegeneration()));
   }
}
