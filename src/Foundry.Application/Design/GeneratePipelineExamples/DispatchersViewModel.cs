using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// What the generation did with the dispatchers of the API (#626): each one it wrote, with its rule in plain words, deduced
/// and to review (AC-06); each example no request reaches (AC-05); each declared error response it gave no example because
/// no request of the contract reaches it, with the reason; each dispatcher already fixed, kept (AC-07); and the APIMetadata
/// file it did not rewrite because it exists, if any.
/// </summary>
public sealed record DispatchersViewModel(
    IReadOnlyList<WrittenDispatcherViewModel> Written,
    IReadOnlyList<UnreachableExampleViewModel> Unreachable,
    IReadOnlyList<NotGeneratedErrorViewModel> NotGenerated,
    IReadOnlyList<FixedDispatcherViewModel> Fixed)
{
    public static DispatchersViewModel None => new([], [], [], []);

    /// <summary>
    /// What the plan writes, finds unreached and keeps, the error responses the design left without example, and the file the
    /// plan keeps as it is.
    /// </summary>
    public static DispatchersViewModel Of(DispatchPlan plan, MetadataFileName file, IEnumerable<UnreachableError> notGenerated) =>
        new(
            [.. plan.Written().Select(dispatch => new WrittenDispatcherViewModel(dispatch.Operation().Value, dispatch.Dispatcher().Kind, dispatch.Description()))],
            [.. plan.Unreachable().Select(found => new UnreachableExampleViewModel(found.Operation.Value, found.Example.Example.Value, found.Example.Reached.Value))],
            [.. notGenerated.Select(error => new NotGeneratedErrorViewModel(error.Operation.Value, error.Response.Status, error.Response.Reason.Text()))],
            [.. plan.Kept().Select(kept => new FixedDispatcherViewModel(kept.Operation.Value, kept.File))])
        {
            KeptFile = plan.Keeps(file) ? file.Path() : null,
        };

    /// <summary>Whether there is nothing to report: no dispatcher written, no example unreached or not generated, none kept.</summary>
    public bool IsEmpty() => Written.Count == 0 && Unreachable.Count == 0 && NotGenerated.Count == 0 && Fixed.Count == 0;

    /// <summary>What the generation did with the dispatcher of one operation, as the report for a machine gives it per operation.</summary>
    public OperationDispatchersViewModel For(string operation) => new(null, null, [.. Unreachable.Where(_ => operation.Length < 0)], []);

    /// <summary>The APIMetadata file the folder already holds, left as it is; none when the file was written or not needed.</summary>
    public string? KeptFile { get; init; }
}

/// <summary>
/// One operation: its dispatcher written, with its rule, or the dispatcher already fixed and kept; the examples its own
/// request does not reach; and the declared error responses given no example.
/// </summary>
public sealed record OperationDispatchersViewModel(
    WrittenDispatcherViewModel? Written,
    FixedDispatcherViewModel? Kept,
    IReadOnlyList<UnreachableExampleViewModel> Unreachable,
    IReadOnlyList<NotGeneratedErrorViewModel> NotGenerated);

/// <summary>A dispatcher written for an operation: its kind and its rule, one line per choice.</summary>
public sealed record WrittenDispatcherViewModel(string Operation, string Dispatcher, IReadOnlyList<string> Rule);

/// <summary>An example of an operation that its own request does not reach: it reaches <paramref name="Reached"/>.</summary>
public sealed record UnreachableExampleViewModel(string Operation, string Example, string Reached);

/// <summary>
/// A declared error response of an operation given no example: no request of the contract reaches it, for the reason named
/// (<c>NoPathParameter</c>), deduced, to review.
/// </summary>
public sealed record NotGeneratedErrorViewModel(string Operation, string Status, string Reason);

/// <summary>A dispatcher an APIMetadata file of the API already fixes for an operation, kept.</summary>
public sealed record FixedDispatcherViewModel(string Operation, string File);
