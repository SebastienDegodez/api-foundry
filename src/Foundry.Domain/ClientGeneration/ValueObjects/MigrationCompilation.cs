using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What a migration touches of the consumer's code (FR-505): each line that compiles against their client and no longer
/// against the client of the version aimed at is a touched call when a breaking change explains it, and counts once whatever
/// the number of its changes. A breaking change that touches no line is told apart, to check by hand, never counted.
/// </summary>
public sealed record MigrationCompilation(CompilerRuns Runs, ChangeTraces Traces)
{
    /// <summary>The touched calls, by file and line.</summary>
    public IReadOnlyList<TouchedCall> TouchedCalls() => [.. Runs.Broken()
        .Select(line => new TouchedCall(line.Key, Traces.TouchedBy(line).ToValueList()))
        .Where(call => call.Changes.Count > 0)];

    /// <summary>The lines that no longer compile without a breaking change to explain them: what an earlier line breaks further on, or a name the generator changed.</summary>
    public IReadOnlyList<UnexplainedLine> UnexplainedLines() => [.. Runs.Broken()
        .Where(line => Traces.TouchedBy(line).Count == 0)
        .Select(line => new UnexplainedLine(line.Key, line.First().Words.Message))];

    /// <summary>
    /// The breaking changes that touch no line that no longer compiles, to check by hand. The one place that decides what
    /// becomes of them: told apart, not counted.
    /// </summary>
    public IReadOnlyList<ClassifiedChange> ChangesToCheck() => Traces.Except(TouchedCalls().SelectMany(call => call.Changes));

    /// <summary>
    /// The projects not read to the end, whose lines may be missing from the list. When they leave nothing to list, the
    /// analysis is refused with <see cref="ConsumerNotReadException"/>: « nothing touched » would be a guess.
    /// </summary>
    public IReadOnlyList<RepositoryPath> UnreadProjects()
    {
        var unread = Runs.Unread();
        return unread.Count > 0 && !Runs.Broken().Any() ? throw new ConsumerNotReadException(unread) : unread;
    }

    /// <summary>How many lines did not compile before the migration, which are not of it.</summary>
    public int AlreadyFailing() => Runs.AlreadyFailing();
}
