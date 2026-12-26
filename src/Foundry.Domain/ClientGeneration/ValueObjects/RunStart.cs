namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What a forge tells of the start of a run (EP-007): the event on GitHub (<c>schedule</c>), or the identifier of the pipeline on Azure DevOps, whose
/// tokens tell no event. Never both.
/// </summary>
public sealed record RunStart(string? Event, string? Pipeline)
{
    /// <summary>The events the workflow of an SDK repository starts on: the one Foundry sends, the nightly check, a person by hand.</summary>
    private static readonly string[] Regenerations = ["repository_dispatch", "schedule", "workflow_dispatch"];

    /// <summary>
    /// Whether it is the start of a regeneration, by this pipeline, none on a forge whose pipelines have no identifier. A run that names a pipeline is
    /// believed for that one alone: who may create another one in the project makes it run what they typed, on any branch.
    /// </summary>
    internal bool Regenerates(string? pipeline) => Pipeline is null ? pipeline is null && Regenerations.Contains(Event) : Event is null && Pipeline == pipeline;
}
