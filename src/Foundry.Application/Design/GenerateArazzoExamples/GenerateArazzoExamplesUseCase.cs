using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateArazzoExamplesCommand"/> (E3.8): the API ownership rule first, then the team space's
/// generation settings, the existing Arazzo document (<see cref="IArazzoReaderGateway"/>) and the contract, read as a
/// workflow reads it and as a generation designs from it; the domain gives each step an example, reused from the contract
/// or designed with the identifiers the earlier steps propagate, or flags it. When at least one example is designed, the
/// valid ones are written as the API's APIExamples file and submitted, one review item each, technique <c>arazzo</c>, with
/// the contract for the checks of E1.10. Answers what each step was given.
/// </summary>
public sealed class GenerateArazzoExamplesUseCase
{
    private readonly ApiChangeRights rights;
    private readonly IGenerationSettings generationSettings;
    private readonly ArazzoInputs inputs;
    private readonly ArazzoProposal proposal;

    public GenerateArazzoExamplesUseCase(
        ApiChangeRights rights,
        IGenerationSettings generationSettings,
        IArazzoReaderGateway arazzoReader,
        IWorkflowContractsGateway workflowContracts,
        IContractReaderGateway contractReader,
        IApiExamplesWriterGateway apiExamplesWriter,
        SubmitProposalUseCase submitProposal,
        IDrawSource draws)
    {
        this.rights = rights;
        this.generationSettings = generationSettings;
        inputs = new ArazzoInputs(arazzoReader, workflowContracts, contractReader, draws);
        proposal = new ArazzoProposal(apiExamplesWriter, submitProposal);
    }

    public ArazzoExamplesViewModel Generate(GenerateArazzoExamplesCommand command)
    {
        rights.RequireChangeOf(command.TeamSpaceId, command.Contract);
        var settings = generationSettings.Of(command.TeamSpaceId);
        var written = inputs.ArazzoReader.Read(command.Arazzo);
        var rest = inputs.ContractReader.Read(command.Contract);
        var completed = ArazzoExampleDesigner.Complete(
            written,
            new ArazzoContract(inputs.WorkflowContracts.Read(command.Contract), rest),
            ValueResolution
                .Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), inputs.Draws)
                .With(TeamDictionaryDrafts.Dictionaries(settings, inputs.Draws))
                .With(TeamDictionaryDrafts.Memory(settings, inputs.Draws)));
        var submitted = !completed.Designed.IsEmpty();
        if (submitted)
        {
            proposal.Submit(command, rest.Api, completed.Designed);
        }
        return new ArazzoExamplesViewModel(
            command.Arazzo.Name,
            submitted,
            [.. completed.Workflows.Select(View)],
            written.Workflows.Count - completed.Workflows.Count);
    }

    private static ArazzoExamplesViewModel.ArazzoWorkflowView View(CompletedWorkflow workflow) =>
        new(workflow.WorkflowId, [.. workflow.Steps.Select(View)]);

    private static ArazzoExamplesViewModel.ArazzoStepView View(CompletedStep step)
    {
        var position = step.Heading.Position;
        var stepId = step.Heading.Text;
        return step.Outcome switch
        {
            GivenExample given => new ArazzoExamplesViewModel.ArazzoStepView(
                position,
                stepId,
                given.Chosen.Operation.Key.Value,
                given.Chosen.Example.Name,
                given.Provenance.Reuse.Code(),
                [.. given.Provenance.Values.Select(value => new ArazzoExamplesViewModel.PropagatedView(value.Parameter, value.Source.Expression, value.Value()))],
                string.Empty,
                string.Empty),
            FlaggedStep flagged => new ArazzoExamplesViewModel.ArazzoStepView(
                position, stepId, string.Empty, string.Empty, string.Empty, [], flagged.Flag.Code(), flagged.Detail),
            // Stryker disable once String : the text of an exception no step outcome can reach, never read by a person
            _ => throw new InvalidOperationException("Unknown step outcome: " + step.Outcome),
        };
    }

    /// <summary>The gateways that read the document and the contract, and the draws.</summary>
    private sealed record ArazzoInputs(
        IArazzoReaderGateway ArazzoReader, IWorkflowContractsGateway WorkflowContracts, IContractReaderGateway ContractReader, IDrawSource Draws);

    /// <summary>Writes and submits the designed examples as a proposal.</summary>
    private sealed record ArazzoProposal(IApiExamplesWriterGateway Writer, SubmitProposalUseCase SubmitProposal)
    {
        internal void Submit(GenerateArazzoExamplesCommand command, ApiIdentity api, ExampleSet designed)
        {
            var slug = ApiSlug.Of(api);
            var file = new SubmittedFile(new ExamplesFileName(slug).Path(), Writer.Write(api, designed.Valid()));
            SubmitProposal.Handle(new SubmitProposalCommand(
                command.ProposalId,
                command.TeamSpaceId,
                api.Name.Value,
                api.Version.Value,
                slug.Value,
                [file],
                [.. designed.Stream().Select(ExampleDrafts.Draft)],
                [],
                [],
                [],
                new SubmittedFile(command.Contract.Name, command.Contract.Content)));
        }
    }
}
