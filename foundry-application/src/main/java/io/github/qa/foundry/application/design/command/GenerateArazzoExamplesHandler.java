package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.command.ArazzoExamples.ArazzoStepView;
import io.github.qa.foundry.application.design.command.ArazzoExamples.ArazzoWorkflowView;
import io.github.qa.foundry.application.design.command.ArazzoExamples.PropagatedView;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ArazzoReader;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.teamcontext.api.GenerationSettings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.ApiSlug;
import io.github.qa.foundry.domain.design.ArazzoContract;
import io.github.qa.foundry.domain.design.ArazzoExampleDesigner;
import io.github.qa.foundry.domain.design.CompletedStep;
import io.github.qa.foundry.domain.design.CompletedWorkflow;
import io.github.qa.foundry.domain.design.CompletedWorkflows;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExamplesFileName;
import io.github.qa.foundry.domain.design.FlaggedStep;
import io.github.qa.foundry.domain.design.GivenExample;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.ValueLanguage;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.design.WrittenWorkflows;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;

/**
 * Handles {@link GenerateArazzoExamples} (E3.8): the API ownership rule first,
 * then the team space's generation settings, the existing Arazzo document
 * ({@link ArazzoReader}) and the contract, read as a workflow reads it and as a
 * generation designs from it; the domain gives each step an example, reused
 * from the contract or designed with the identifiers the earlier steps
 * propagate, or flags it. When at least one example is designed, the valid ones
 * are written as the API's APIExamples file and submitted, one review item
 * each, technique {@code arazzo}, with the contract for the checks of E1.10.
 * Answers what each step was given.
 */
public final class GenerateArazzoExamplesHandler {
   private final ApiChangeRights rights;
   private final RetrieveGenerationSettingsHandler retrieveSettings;
   private final ArazzoInputs inputs;
   private final ArazzoProposal proposal;
   private final ArazzoExampleDesigner designer = new ArazzoExampleDesigner();

   public GenerateArazzoExamplesHandler(ApiChangeRights rights, RetrieveGenerationSettingsHandler retrieveSettings,
         ArazzoReader arazzoReader, WorkflowContracts workflowContracts, ContractReader contractReader,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, DrawSource draws) {
      this.rights = rights;
      this.retrieveSettings = retrieveSettings;
      this.inputs = new ArazzoInputs(arazzoReader, workflowContracts, contractReader, draws);
      this.proposal = new ArazzoProposal(apiExamplesWriter, submitProposal);
   }

   public ArazzoExamples handle(GenerateArazzoExamples command) {
      rights.requireChangeOf(command.teamSpaceId(), command.contract());
      GenerationSettings settings = retrieveSettings.handle(new RetrieveGenerationSettings(command.teamSpaceId()));
      WrittenWorkflows written = inputs.arazzoReader.read(command.arazzo());
      RestContract rest = inputs.contractReader.read(command.contract());
      CompletedWorkflows completed = designer.complete(written,
            new ArazzoContract(inputs.workflowContracts.read(command.contract()), rest),
            ValueResolution
                  .of(settings.seed(), settings.examples(), ValueLanguage.of(settings.language()), inputs.draws)
                  .with(TeamDictionaryDrafts.dictionaries(settings, inputs.draws))
                  .with(TeamDictionaryDrafts.memory(settings, inputs.draws)));
      boolean submitted = !completed.designed().isEmpty();
      if (submitted) {
         proposal.submit(command, rest.api(), completed.designed());
      }
      return new ArazzoExamples(command.arazzo().name(), submitted,
            completed.workflows().stream().map(GenerateArazzoExamplesHandler::view).toList(),
            written.workflows().size() - completed.workflows().size());
   }

   private static ArazzoWorkflowView view(CompletedWorkflow workflow) {
      return new ArazzoWorkflowView(workflow.workflowId(),
            workflow.steps().stream().map(GenerateArazzoExamplesHandler::view).toList());
   }

   private static ArazzoStepView view(CompletedStep step) {
      int position = step.heading().position();
      String stepId = step.heading().text();
      return switch (step.outcome()) {
         case GivenExample given -> new ArazzoStepView(position, stepId, given.chosen().operation().key().value(),
               given.chosen().example().name(), given.provenance().reuse().code(),
               given.provenance().values().stream()
                     .map(value -> new PropagatedView(value.parameter(), value.source().expression(), value.value()))
                     .toList(),
               "", "");
         case FlaggedStep flagged ->
            new ArazzoStepView(position, stepId, "", "", "", List.of(), flagged.flag().code(), flagged.detail());
      };
   }

   /** The gateways that read the document and the contract, and the draws. */
   private record ArazzoInputs(ArazzoReader arazzoReader, WorkflowContracts workflowContracts,
         ContractReader contractReader, DrawSource draws) {
   }

   /** Writes and submits the designed examples as a proposal. */
   private record ArazzoProposal(ApiExamplesWriter writer, SubmitProposalHandler submitProposal) {
      void submit(GenerateArazzoExamples command, ApiIdentity api, ExampleSet designed) {
         ApiSlug slug = ApiSlug.of(api);
         SubmittedFile file = new SubmittedFile(new ExamplesFileName(slug).path(), writer.write(api, designed.valid()));
         submitProposal.handle(new SubmitProposal(command.proposalId(), command.teamSpaceId(), api.name().value(),
               api.version().value(), slug.value(), List.of(file), designed.stream().map(ExampleDrafts::draft).toList(),
               List.of(), List.of(), List.of(),
               Optional.of(new SubmittedFile(command.contract().name(), command.contract().content()))));
      }
   }
}
