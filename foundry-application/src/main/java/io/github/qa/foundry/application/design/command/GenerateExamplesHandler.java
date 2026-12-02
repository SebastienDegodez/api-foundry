package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.proposal.api.CoverageGapDraft;
import io.github.qa.foundry.application.proposal.api.NoteDraft;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.SubmittedNotice;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.application.teamcontext.api.GenerationSettings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ApiSlug;
import io.github.qa.foundry.domain.design.CoverageGap;
import io.github.qa.foundry.domain.design.DesignNotice;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleDesign;
import io.github.qa.foundry.domain.design.ExamplesFileName;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.ValueLanguage;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.design.ValueTraces;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;

/**
 * Handles {@link GenerateExamples}: requires the team space's generation
 * settings (seed, E1.7; examples mode, E1.16; language), reads the contract,
 * designs its examples with the selected techniques, each one taken from the
 * algorithm catalogue, and the value resolution of PRD §9, its generators
 * drawing from the {@link DrawSource} port keyed by the seed, writes them as
 * the API's APIExamples file and submits the file, one review item per example
 * with its values and their origins (E1.8), what no technique could cover and
 * the design notices as a proposal.
 */
public final class GenerateExamplesHandler {
   private final RetrieveGenerationSettingsHandler retrieveSettings;
   private final ContractReader contractReader;
   private final ApiExamplesWriter apiExamplesWriter;
   private final SubmitProposalHandler submitProposal;
   private final AlgorithmCatalog catalog;
   private final DrawSource draws;

   public GenerateExamplesHandler(RetrieveGenerationSettingsHandler retrieveSettings, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, AlgorithmCatalog catalog,
         DrawSource draws) {
      this.retrieveSettings = retrieveSettings;
      this.contractReader = contractReader;
      this.apiExamplesWriter = apiExamplesWriter;
      this.submitProposal = submitProposal;
      this.catalog = catalog;
      this.draws = draws;
   }

   public void handle(GenerateExamples command) {
      GenerationSettings settings = retrieveSettings.handle(new RetrieveGenerationSettings(command.teamSpaceId()));
      RestContract contract = contractReader.read(command.contract());
      ApiIdentity api = contract.api();
      ExampleDesign design = catalog.designerFor(command.techniques()).design(contract,
            ValueResolution.of(settings.seed(), settings.examples(), ValueLanguage.of(settings.language()), draws));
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
      ValueTraces traces = example.values();
      return new ReviewItemDraft(example.operation(), example.name(), example.technique().text(), example.algorithm(),
            traces.values().stream()
                  .map(trace -> new ValueDraft(trace.path().text(), trace.value().json(), trace.origin().source()))
                  .toList(),
            traces.notes().stream().map(note -> new NoteDraft(note.path().text(), note.reason())).toList());
   }

   private static CoverageGapDraft draft(CoverageGap gap) {
      return new CoverageGapDraft(gap.operation(), gap.field(), gap.label().technique().text(), gap.label().algorithm(),
            gap.reason().text());
   }

   private static SubmittedNotice notice(DesignNotice notice) {
      return new SubmittedNotice(notice.operation(), notice.reason().text());
   }
}
