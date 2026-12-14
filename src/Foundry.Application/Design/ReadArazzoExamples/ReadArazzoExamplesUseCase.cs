using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ReadArazzoExamplesQuery"/> (E3.8): reads the team space's generation settings, the Arazzo document and
/// the contract as <see cref="GenerateArazzoExamplesUseCase"/> does, and completes the steps the same way (the draws are
/// keyed on their inputs, so both give the same examples). Submitted when at least one example is designed. The API
/// ownership rule is checked by the command, which an entry point runs first; this query changes nothing.
/// </summary>
public sealed class ReadArazzoExamplesUseCase(
    IGenerationSettings generationSettings,
    IArazzoReaderGateway arazzoReader,
    IWorkflowContractsGateway workflowContracts,
    IContractReaderGateway contractReader,
    IDrawSource draws)
{
    public ArazzoExamplesViewModel Handle(ReadArazzoExamplesQuery query)
    {
        var settings = generationSettings.Of(query.TeamSpaceId);
        var written = arazzoReader.Read(query.Arazzo);
        var rest = contractReader.Read(query.Contract);
        var completed = ArazzoExampleDesigner.Complete(
            written,
            new ArazzoContract(workflowContracts.Read(query.Contract), rest),
            ValueResolution
                .Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(TeamDictionaryDrafts.Dictionaries(settings, draws))
                .With(TeamDictionaryDrafts.Memory(settings, draws)));
        return new ArazzoExamplesViewModel(
            query.Arazzo.Name,
            !completed.Designed.IsEmpty(),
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
}
