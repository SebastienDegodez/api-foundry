using Foundry.Domain.SharedKernel;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Read model of <see cref="PlanExamplesMergeQuery"/>: the text to write at the API's examples file, none when nothing is
/// new or no file is merged into, and per operation of the contract what the merge finds.
/// </summary>
public sealed record ExamplesMergeViewModel(string? Merged, ValueList<OperationMergeViewModel> Operations);

/// <summary>
/// One operation: the statuses its contract declares, the examples the API's files already name, the proposed examples
/// the merge adds and those it leaves out because a file of the API already names them.
/// </summary>
public sealed record OperationMergeViewModel(string Operation, ValueList<string> DeclaredStatuses, ValueList<string> Existing, ValueList<string> New, ValueList<SkippedExampleViewModel> Skipped);

/// <summary>A proposed example left out: its name and the file of the API that already names it for the operation.</summary>
public sealed record SkippedExampleViewModel(string Name, string File);
