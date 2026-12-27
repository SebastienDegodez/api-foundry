namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What a forge tells of the start of a run (EP-007): the event on GitHub (<c>schedule</c>), or the identifier of the pipeline on Azure DevOps, whose
/// tokens tell no event. Never both.
/// </summary>
public sealed record RunStart(string? Event, string? Pipeline)
{
    /// <summary>
    /// Whether it is the start of a regeneration, by this pipeline, none on a forge whose pipelines have no identifier. A run that names a pipeline is
    /// believed for that one alone: who may create another one in the project makes it run what they typed, on any branch.
    /// </summary>
    internal bool Regenerates(string? pipeline) => Pipeline == pipeline && (pipeline is not null || IsRegenerationEvent());

    /// <summary>Whether the workflow of an SDK repository starts on this event: the one Foundry sends, the nightly check, a person by hand.</summary>
    private bool IsRegenerationEvent() => Event is "repository_dispatch" or "schedule" or "workflow_dispatch";
}
