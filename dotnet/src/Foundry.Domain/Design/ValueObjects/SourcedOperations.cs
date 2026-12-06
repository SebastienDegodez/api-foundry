namespace Foundry.Domain.Design;

/// <summary>
/// The operations of the contract and the source description of the Arazzo it stands for (<see cref="ArazzoSources"/>):
/// a step qualified by another names none.
/// </summary>
internal sealed record SourcedOperations(WorkflowOperations Operations, string? Source)
{
    /// <summary>The operation of the contract the step names, if it names one.</summary>
    internal WorkflowOperation? Named(WrittenOperation written) =>
        written.Source() is { } named && named != Source ? null : written.In(Operations);

    /// <summary>What a <c>NoOperation</c> flag names.</summary>
    internal string Detail(WrittenOperation written) => written.Detail(Source);
}
