using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The completion of an existing Arazzo document (E3.8), shared by <see cref="GenerateArazzoExamplesUseCase"/> and
/// <see cref="ReadArazzoExamplesUseCase"/>: the same generation settings, the same readings and the same draws give the same
/// examples, so the preview answers what the command gave. Holds no port: the callers read the ports and pass what they read.
/// </summary>
internal static class ArazzoCompletions
{
    internal static CompletedWorkflows Complete(
        GenerationSettings settings, WrittenWorkflows written, WorkflowContract workflowContract, RestContract rest, IDrawSource draws) =>
        ArazzoExampleDesigner.Complete(
            written,
            new ArazzoContract(workflowContract, rest),
            ValueResolution
                .Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(TeamDictionaryDrafts.Dictionaries(settings, draws))
                .With(TeamDictionaryDrafts.Memory(settings, draws)));
}
