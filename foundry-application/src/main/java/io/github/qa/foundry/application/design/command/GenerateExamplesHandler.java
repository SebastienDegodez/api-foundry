package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiOutputs;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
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
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamSkillsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamSkillFiles;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ApiSlug;
import io.github.qa.foundry.domain.design.CoverageGap;
import io.github.qa.foundry.domain.design.DesignNotice;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.design.ExampleDesign;
import io.github.qa.foundry.domain.design.AiExamplesFile;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExamplesFileName;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.TeamDictionaries;
import io.github.qa.foundry.domain.design.ValueLanguage;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.shared.DisabledAlgorithms;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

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
 * ({@code UnusedDictionary}, story #55) as a proposal. A team space that allows
 * an AI provider gets the gaps of the design filled by it at rank 6
 * ({@link AiGapFilling}), and the examples holding such a value in the AI
 * examples file flagged for review (E4.4, E4.5).
 */
public final class GenerateExamplesHandler {
   private final RetrieveGenerationSettingsHandler retrieveSettings;
   private final ContractReader contractReader;
   private final ApiExamplesWriter apiExamplesWriter;
   private final SubmitProposalHandler submitProposal;
   private final AlgorithmCatalog catalog;
   private final DrawSource draws;
   private final AiGapFilling aiGapFilling;

   public GenerateExamplesHandler(RetrieveGenerationSettingsHandler retrieveSettings, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, AlgorithmCatalog catalog,
         DrawSource draws) {
      this(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, catalog, draws,
            new RetrieveAiChoiceHandler(teamSpace -> Optional.empty()), new NoAiEngine(), new NoAiUsage());
   }

   /**
    * The same handler on an instance whose AI engines a team space may choose
    * among those enabled for it, each call kept in its journal (E4.5, §11 Audit).
    */
   public GenerateExamplesHandler(RetrieveGenerationSettingsHandler retrieveSettings, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, AlgorithmCatalog catalog,
         DrawSource draws, RetrieveAiChoiceHandler retrieveAiChoice, AiEngine engine, AiUsageJournal journal) {
      this(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, catalog, draws, retrieveAiChoice,
            engine, journal, new RetrieveTeamSkillsHandler(TeamSkillFiles.none()));
   }

   /**
    * The same handler whose AI applies the skills and agents of the company and of
    * the team space (E4.1), every generation asking the AI again: no output is
    * kept.
    */
   public GenerateExamplesHandler(RetrieveGenerationSettingsHandler retrieveSettings, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, AlgorithmCatalog catalog,
         DrawSource draws, RetrieveAiChoiceHandler retrieveAiChoice, AiEngine engine, AiUsageJournal journal,
         RetrieveTeamSkillsHandler retrieveSkills) {
      this(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, catalog, draws, retrieveAiChoice,
            engine, journal, retrieveSkills, AiOutputs.none());
   }

   /**
    * The same handler whose AI outputs, once written, are taken again until a
    * person asks for new ones or the operation changes (E1.7).
    */
   public GenerateExamplesHandler(RetrieveGenerationSettingsHandler retrieveSettings, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, AlgorithmCatalog catalog,
         DrawSource draws, RetrieveAiChoiceHandler retrieveAiChoice, AiEngine engine, AiUsageJournal journal,
         RetrieveTeamSkillsHandler retrieveSkills, AiOutputs aiOutputs) {
      this.retrieveSettings = retrieveSettings;
      this.contractReader = contractReader;
      this.apiExamplesWriter = apiExamplesWriter;
      this.submitProposal = submitProposal;
      this.catalog = catalog;
      this.draws = draws;
      this.aiGapFilling = new AiGapFilling(retrieveAiChoice, engine, journal, retrieveSkills, aiOutputs);
   }

   public void handle(GenerateExamples command) {
      GenerationSettings settings = retrieveSettings.handle(new RetrieveGenerationSettings(command.teamSpaceId()));
      RestContract contract = contractReader.read(command.contract());
      ApiIdentity api = contract.api();
      TeamDictionaries dictionaries = TeamDictionaryDrafts.dictionaries(settings, draws);
      ExampleDesign design = aiGapFilling
            .design(command.teamSpaceId(), catalog.designerFor(enabled(command.techniques(), settings.disabled())),
                  contract,
                  ValueResolution.of(settings.seed(), settings.examples(), ValueLanguage.of(settings.language()), draws)
                        .with(dictionaries).with(TeamDictionaryDrafts.memory(settings, draws)),
                  command.aiRegeneration());
      ApiSlug slug = ApiSlug.of(api);
      submitProposal.handle(new SubmitProposal(command.proposalId(), command.teamSpaceId(), api.name().value(),
            api.version().value(), slug.value(), files(api, slug, design.examples()),
            design.examples().stream().map(ExampleDrafts::draft).toList(),
            design.gaps().stream().map(GenerateExamplesHandler::draft).toList(),
            design.notices().stream().map(GenerateExamplesHandler::notice).toList(),
            TeamDictionaryDrafts.unusedIn(dictionaries, contract),
            Optional.of(new SubmittedFile(command.contract().name(), command.contract().content()))));
   }

   /**
    * The techniques the team left on: one whose algorithm the team switched off is
    * not run, and produces no example (E1.12).
    */
   private static List<Technique> enabled(List<Technique> techniques, DisabledAlgorithms disabled) {
      return techniques.stream().filter(technique -> technique.algorithm().filter(disabled::disables).isEmpty())
            .toList();
   }

   /**
    * The examples file, and apart the AI examples file headed by its mention when
    * an example holds a value the AI proposed (E4.4); the examples file is left
    * out only when every example went to the AI file.
    */
   private List<SubmittedFile> files(ApiIdentity api, ApiSlug slug, ExampleSet examples) {
      ExampleSet suggested = examples.suggestedByAi();
      ExampleSet others = examples.withoutAi();
      AiExamplesFile aiFile = new AiExamplesFile(slug);
      Stream<SubmittedFile> examplesFile = Stream.of(others).filter(kept -> !kept.isEmpty() || suggested.isEmpty())
            .map(kept -> new SubmittedFile(new ExamplesFileName(slug).path(), apiExamplesWriter.write(api, kept)));
      Stream<SubmittedFile> flagged = Stream.of(suggested).filter(kept -> !kept.isEmpty())
            .map(kept -> new SubmittedFile(aiFile.path(), aiFile.flagged(apiExamplesWriter.write(api, kept))));
      return Stream.concat(examplesFile, flagged).toList();
   }

   private static CoverageGapDraft draft(CoverageGap gap) {
      return new CoverageGapDraft(gap.operation(), gap.field(), gap.label().technique().text(), gap.label().algorithm(),
            gap.reason().text());
   }

   private static SubmittedNotice notice(DesignNotice notice) {
      return new SubmittedNotice(notice.operation(), notice.reason().text());
   }
}
