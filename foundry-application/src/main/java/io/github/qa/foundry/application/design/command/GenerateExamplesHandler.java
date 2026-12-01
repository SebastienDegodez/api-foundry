package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;

/**
 * Handles {@link GenerateExamples}. Skeleton: behaviour comes with the story's
 * delivery.
 */
public final class GenerateExamplesHandler {
   private final ContractReader contractReader;
   private final ApiExamplesWriter apiExamplesWriter;
   private final SubmitProposalHandler submitProposal;

   public GenerateExamplesHandler(ContractReader contractReader, ApiExamplesWriter apiExamplesWriter,
         SubmitProposalHandler submitProposal) {
      this.contractReader = contractReader;
      this.apiExamplesWriter = apiExamplesWriter;
      this.submitProposal = submitProposal;
   }

   public void handle(GenerateExamples command) {
   }
}
