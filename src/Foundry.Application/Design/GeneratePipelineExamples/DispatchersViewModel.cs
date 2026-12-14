using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// What the generation did with the dispatchers of the API (#626): each one it wrote, with its rule in plain words, deduced
/// and to review (AC-06); each example no request reaches (AC-05); each dispatcher already fixed, kept (AC-07); and the
/// APIMetadata file it did not rewrite because it exists, if any.
/// </summary>
public sealed record DispatchersViewModel(
    IReadOnlyList<WrittenDispatcherViewModel> Written,
    IReadOnlyList<UnreachableExampleViewModel> Unreachable,
    IReadOnlyList<FixedDispatcherViewModel> Fixed)
{
    public static DispatchersViewModel None => new([], [], []);

    /// <summary>What the plan writes, finds unreached and keeps, and the file it keeps as it is.</summary>
    public static DispatchersViewModel Of(DispatchPlan plan, MetadataFileName file) =>
        new(
            [.. plan.Written().Select(dispatch => new WrittenDispatcherViewModel(dispatch.Operation().Value, dispatch.Dispatcher().Kind, dispatch.Description()))],
            [.. plan.Unreachable().Select(found => new UnreachableExampleViewModel(found.Operation.Value, found.Example.Example.Value, found.Example.Reached.Value))],
            [.. plan.Kept().Select(kept => new FixedDispatcherViewModel(kept.Operation.Value, kept.File))])
        {
            KeptFile = plan.Keeps(file) ? file.Path() : null,
        };

    /// <summary>Whether there is nothing to report: no dispatcher written, no example unreached, none kept.</summary>
    public bool IsEmpty() => Written.Count == 0 && Unreachable.Count == 0 && Fixed.Count == 0;

    /// <summary>The APIMetadata file the folder already holds, left as it is; none when the file was written or not needed.</summary>
    public string? KeptFile { get; init; }
}

/// <summary>A dispatcher written for an operation: its kind and its rule, one line per choice.</summary>
public sealed record WrittenDispatcherViewModel(string Operation, string Dispatcher, IReadOnlyList<string> Rule);

/// <summary>An example of an operation that its own request does not reach: it reaches <paramref name="Reached"/>.</summary>
public sealed record UnreachableExampleViewModel(string Operation, string Example, string Reached);

/// <summary>A dispatcher an APIMetadata file of the API already fixes for an operation, kept.</summary>
public sealed record FixedDispatcherViewModel(string Operation, string File);
