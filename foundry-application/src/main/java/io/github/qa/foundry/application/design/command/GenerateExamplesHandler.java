package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.SubmittedNotice;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSeed;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSeedHandler;
import io.github.qa.foundry.domain.design.ApiSlug;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExamplesFileName;
import io.github.qa.foundry.domain.design.DesignNotice;
import io.github.qa.foundry.domain.design.ExampleDesign;
import io.github.qa.foundry.domain.design.ExampleDesigner;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;

/**
 * Handles {@link GenerateExamples}: requires the team space's seed (E1.7),
 * reads the contract, designs its examples with the standard techniques
 * (nominal, declared errors and their negatives), writes them as the API's
 * APIExamples file and submits the file, one review item per example and the
 * design notices as a proposal.
 */
public final class GenerateExamplesHandler {
   private final RetrieveGenerationSeedHandler retrieveSeed;
   private final ContractReader contractReader;
   private final ApiExamplesWriter apiExamplesWriter;
   private final SubmitProposalHandler submitProposal;
   private final ExampleDesigner designer = ExampleDesigner.standard();

   public GenerateExamplesHandler(RetrieveGenerationSeedHandler retrieveSeed, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal) {
      this.retrieveSeed = retrieveSeed;
      this.contractReader = contractReader;
      this.apiExamplesWriter = apiExamplesWriter;
      this.submitProposal = submitProposal;
   }

   public void handle(GenerateExamples command) {
      // No value is drawn from the seed until generators.format v1 exists (rank 5
      // of PRD §9): a team space without seed is refused before anything is read.
      retrieveSeed.handle(new RetrieveGenerationSeed(command.teamSpaceId()));
      RestContract contract = contractReader.read(command.contract());
      ApiIdentity api = contract.api();
      ExampleDesign design = designer.design(contract);
      ExampleSet examples = design.examples();
      ApiSlug slug = ApiSlug.of(api);
      SubmittedFile file = new SubmittedFile(new ExamplesFileName(slug).path(), apiExamplesWriter.write(api, examples));
      submitProposal.handle(
            new SubmitProposal(command.proposalId(), command.teamSpaceId(), api.name().value(), api.version().value(),
                  slug.value(), List.of(file), examples.stream().map(GenerateExamplesHandler::draft).toList(),
                  design.notices().stream().map(GenerateExamplesHandler::notice).toList()));
   }

   private static SubmittedNotice notice(DesignNotice notice) {
      return new SubmittedNotice(notice.operation(), notice.reason().text());
   }

   private static ReviewItemDraft draft(Example example) {
      return new ReviewItemDraft(example.operation(), example.name(), example.technique().text());
   }
}
