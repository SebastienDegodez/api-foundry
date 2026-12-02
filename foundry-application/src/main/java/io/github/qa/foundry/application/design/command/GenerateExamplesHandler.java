package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.proposal.api.CoverageGapDraft;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.SubmittedNotice;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSeed;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSeedHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ApiSlug;
import io.github.qa.foundry.domain.design.CoverageGap;
import io.github.qa.foundry.domain.design.DesignNotice;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleDesign;
import io.github.qa.foundry.domain.design.ExamplesFileName;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;

/**
 * Handles {@link GenerateExamples}: requires the team space's seed (E1.7),
 * reads the contract, designs its examples with the selected techniques, each
 * one taken from the algorithm catalogue, writes them as the API's APIExamples
 * file and submits the file, one review item per example, what no technique
 * could cover and the design notices as a proposal.
 */
public final class GenerateExamplesHandler {
   private final RetrieveGenerationSeedHandler retrieveSeed;
   private final ContractReader contractReader;
   private final ApiExamplesWriter apiExamplesWriter;
   private final SubmitProposalHandler submitProposal;
   private final AlgorithmCatalog catalog;

   public GenerateExamplesHandler(RetrieveGenerationSeedHandler retrieveSeed, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, AlgorithmCatalog catalog) {
      this.retrieveSeed = retrieveSeed;
      this.contractReader = contractReader;
      this.apiExamplesWriter = apiExamplesWriter;
      this.submitProposal = submitProposal;
      this.catalog = catalog;
   }

   public void handle(GenerateExamples command) {
      // No value is drawn from the seed until generators.format v1 exists (rank 5
      // of PRD §9): a team space without seed is refused before anything is read.
      retrieveSeed.handle(new RetrieveGenerationSeed(command.teamSpaceId()));
      RestContract contract = contractReader.read(command.contract());
      ApiIdentity api = contract.api();
      ExampleDesign design = catalog.designerFor(command.techniques()).design(contract);
      ApiSlug slug = ApiSlug.of(api);
      SubmittedFile file = new SubmittedFile(new ExamplesFileName(slug).path(),
            apiExamplesWriter.write(api, design.examples()));
      submitProposal.handle(
            new SubmitProposal(command.proposalId(), command.teamSpaceId(), api.name().value(), api.version().value(),
                  slug.value(), List.of(file), design.examples().stream().map(GenerateExamplesHandler::draft).toList(),
                  design.gaps().stream().map(GenerateExamplesHandler::draft).toList(),
                  design.notices().stream().map(GenerateExamplesHandler::notice).toList()));
   }

   private static ReviewItemDraft draft(Example example) {
      return new ReviewItemDraft(example.operation(), example.name(), example.technique().text(), example.algorithm());
   }

   private static CoverageGapDraft draft(CoverageGap gap) {
      return new CoverageGapDraft(gap.operation(), gap.field(), gap.label().technique().text(), gap.label().algorithm(),
            gap.reason().text());
   }

   private static SubmittedNotice notice(DesignNotice notice) {
      return new SubmittedNotice(notice.operation(), notice.reason().text());
   }
}
