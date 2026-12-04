package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.proposal.api.CoverageGapDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.SubmittedNotice;
import io.github.qa.foundry.application.teamcontext.api.GenerationSettings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ApiSlug;
import io.github.qa.foundry.domain.design.CoverageGap;
import io.github.qa.foundry.domain.design.DesignNotice;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.design.ExampleDesign;
import io.github.qa.foundry.domain.design.ExamplesFileName;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.TeamDictionaries;
import io.github.qa.foundry.domain.design.ValueLanguage;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;

/**
 * Handles {@link GenerateExamples}: requires the team space's generation
 * settings (seed, E1.7; examples mode, E1.16; language; dictionaries, E1.1),
 * reads the contract, designs its examples with the selected techniques, each
 * one taken from the algorithm catalogue, and the value resolution of PRD §9,
 * the team's dictionaries at rank 3 and its generators drawing from the
 * {@link DrawSource} port keyed by the seed, writes them as the API's
 * APIExamples file and submits the file, one review item per example with its
 * values and their origins (E1.8), what no technique could cover, the design
 * notices and a note for each dictionary whose field the contract lacks
 * ({@code UnusedDictionary}, story #55) as a proposal.
 */
public final class GenerateExamplesHandler {
   private static final AiEngine NO_ENGINE = new AiEngine() {
      @Override
      public java.util.List<io.github.qa.foundry.application.design.port.EnabledEngine> enabled() {
         return java.util.List.of();
      }

      @Override
      public Optional<io.github.qa.foundry.application.design.port.AiAnswer> fill(
            io.github.qa.foundry.application.design.port.AiQuestion question) {
         return Optional.empty();
      }
   };
   private final RetrieveGenerationSettingsHandler retrieveSettings;
   private final ContractReader contractReader;
   private final ApiExamplesWriter apiExamplesWriter;
   private final SubmitProposalHandler submitProposal;
   private final AlgorithmCatalog catalog;
   private final DrawSource draws;

   public GenerateExamplesHandler(RetrieveGenerationSettingsHandler retrieveSettings, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, AlgorithmCatalog catalog,
         DrawSource draws) {
      this(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, catalog, draws,
            new RetrieveAiChoiceHandler(teamSpace -> Optional.empty()), NO_ENGINE);
   }

   /**
    * The same handler on an instance whose AI engine a team space may choose
    * (E4.5).
    */
   public GenerateExamplesHandler(RetrieveGenerationSettingsHandler retrieveSettings, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, AlgorithmCatalog catalog,
         DrawSource draws, RetrieveAiChoiceHandler retrieveAiChoice, AiEngine engine) {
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
      TeamDictionaries dictionaries = TeamDictionaryDrafts.dictionaries(settings, draws);
      ExampleDesign design = catalog.designerFor(command.techniques()).design(contract, ValueResolution
            .of(settings.seed(), settings.examples(), ValueLanguage.of(settings.language()), draws).with(dictionaries));
      ApiSlug slug = ApiSlug.of(api);
      SubmittedFile file = new SubmittedFile(new ExamplesFileName(slug).path(),
            apiExamplesWriter.write(api, design.examples()));
      submitProposal.handle(
            new SubmitProposal(command.proposalId(), command.teamSpaceId(), api.name().value(), api.version().value(),
                  slug.value(), List.of(file), design.examples().stream().map(ExampleDrafts::draft).toList(),
                  design.gaps().stream().map(GenerateExamplesHandler::draft).toList(),
                  design.notices().stream().map(GenerateExamplesHandler::notice).toList(),
                  TeamDictionaryDrafts.unusedIn(dictionaries, contract),
                  Optional.of(new SubmittedFile(command.contract().name(), command.contract().content()))));
   }

   private static CoverageGapDraft draft(CoverageGap gap) {
      return new CoverageGapDraft(gap.operation(), gap.field(), gap.label().technique().text(), gap.label().algorithm(),
            gap.reason().text());
   }

   private static SubmittedNotice notice(DesignNotice notice) {
      return new SubmittedNotice(notice.operation(), notice.reason().text());
   }
}
