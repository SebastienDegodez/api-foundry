package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.query.ScenarioLinks;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.proposal.api.ProposalNoteDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.teamcontext.api.GenerationSettings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.ApiSlug;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExamplesFileName;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.ScenarioCoverage;
import io.github.qa.foundry.domain.design.ScenarioExampleDesigner;
import io.github.qa.foundry.domain.design.ScenarioReference;
import io.github.qa.foundry.domain.design.TeamDictionaries;
import io.github.qa.foundry.domain.design.ValueLanguage;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Handles {@link GenerateExamplesFromScenarios}: requires the team space's
 * generation settings, reads the contract, links the scenarios to its
 * operations, designs one example per {@code Examples} row of each linked
 * scenario with the rows as rank 2 of the value resolution (PRD §9), its team's
 * dictionaries at rank 3 and its generators drawing from the {@link DrawSource}
 * port keyed by the seed, writes the valid ones as the API's APIExamples file
 * and submits the file and one review item per example, with its scenario
 * (E1.3), a note for each dictionary whose field the contract lacks and a note
 * {@code UncoveredScenario} for each scenario nothing links and
 * {@code ScenarioWithoutExample} for each linked one that gives no example
 * (E5.2) as a proposal.
 */
public final class GenerateExamplesFromScenariosHandler {
   private final RetrieveGenerationSettingsHandler retrieveSettings;
   private final ContractReader contractReader;
   private final ScenarioLinks scenarioLinks;
   private final ApiExamplesWriter apiExamplesWriter;
   private final SubmitProposalHandler submitProposal;
   private final DrawSource draws;
   private final ScenarioExampleDesigner designer = new ScenarioExampleDesigner();

   public GenerateExamplesFromScenariosHandler(RetrieveGenerationSettingsHandler retrieveSettings,
         ContractReader contractReader, ScenarioLinks scenarioLinks, ApiExamplesWriter apiExamplesWriter,
         SubmitProposalHandler submitProposal, DrawSource draws) {
      this.retrieveSettings = retrieveSettings;
      this.contractReader = contractReader;
      this.scenarioLinks = scenarioLinks;
      this.apiExamplesWriter = apiExamplesWriter;
      this.submitProposal = submitProposal;
      this.draws = draws;
   }

   public void handle(GenerateExamplesFromScenarios command) {
      GenerationSettings settings = retrieveSettings.handle(new RetrieveGenerationSettings(command.teamSpaceId()));
      RestContract contract = contractReader.read(command.contract());
      ApiIdentity api = contract.api();
      TeamDictionaries dictionaries = TeamDictionaryDrafts.dictionaries(settings, draws);
      ScenarioCoverage coverage = scenarioLinks.of(command.teamSpaceId(), contract, command.features());
      ExampleSet examples = designer.design(contract, coverage,
            ValueResolution.of(settings.seed(), settings.examples(), ValueLanguage.of(settings.language()), draws)
                  .with(dictionaries).with(TeamDictionaryDrafts.memory(settings, draws)));
      ApiSlug slug = ApiSlug.of(api);
      SubmittedFile file = new SubmittedFile(new ExamplesFileName(slug).path(),
            apiExamplesWriter.write(api, examples.valid()));
      submitProposal
            .handle(new SubmitProposal(command.proposalId(), command.teamSpaceId(), api.name().value(),
                  api.version().value(), slug.value(), List.of(file),
                  examples.stream().map(ExampleDrafts::draft).toList(), List.of(), List.of(),
                  Stream.concat(TeamDictionaryDrafts.unusedIn(dictionaries, contract).stream(),
                        untraced(coverage, examples)).toList(),
                  Optional.of(new SubmittedFile(command.contract().name(), command.contract().content()))));
   }

   private static Stream<ProposalNoteDraft> untraced(ScenarioCoverage coverage, ExampleSet examples) {
      return Stream.concat(notes(ProposalNote.UNCOVERED_SCENARIO, coverage.uncoveredScenarios()),
            notes(ProposalNote.SCENARIO_WITHOUT_EXAMPLE, coverage.withoutExample(examples)));
   }

   private static Stream<ProposalNoteDraft> notes(String reason, List<ScenarioReference> scenarios) {
      return scenarios.stream().map(scenario -> new ProposalNoteDraft(reason, List.of(scenario.text())));
   }
}
