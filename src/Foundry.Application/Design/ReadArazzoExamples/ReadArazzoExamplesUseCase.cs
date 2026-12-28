using Foundry.Application.Shared;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ReadArazzoExamplesQuery"/> (E3.8): a preview. It reads the team space's generation settings, the Arazzo
/// document and the contract as <see cref="GenerateArazzoExamplesUseCase"/> does, and completes the steps with the same
/// <see cref="ArazzoCompletions"/> (the draws are keyed on their inputs, so both give the same examples). Its
/// <c>Submitted</c> says whether any example is designed; the entry point answers with the command's own outcome, the
/// proposal it finds. It changes nothing.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ReadArazzoExamplesUseCase(IArazzoExampleSources sources, IDrawSource draws, IUserAuthorization user)
{
    public async ValueTask<ArazzoExamplesViewModel> HandleAsync(ReadArazzoExamplesQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var settings = await sources.SettingsAsync(query.TeamSpaceId, cancellationToken);
        var written = await sources.ArazzoAsync(query.Arazzo, cancellationToken);
        var rest = await sources.ContractAsync(query.Contract, cancellationToken);
        var completed = ArazzoCompletions.Complete(settings, written, await sources.WorkflowContractAsync(query.Contract, cancellationToken), rest, draws);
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
