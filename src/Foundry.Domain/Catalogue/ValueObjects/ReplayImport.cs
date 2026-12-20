namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a replay writes and what became of it in Microcks (FR-302, AC-03): its examples, then on the mock of the version
/// replayed since when every one of them is available, as the pass that first saw them dates it, none while they are not,
/// whatever its pull request became; and the last replay test the team's CI launched there (EP-003-S05).
/// </summary>
public sealed record ReplayImport(ReplaySelection Selection, ReplayOnMock OnMock)
{
    /// <summary>These examples, none imported yet.</summary>
    public static ReplayImport Of(ReplaySelection selection) => new(selection, ReplayOnMock.None);

    public DateTimeOffset? ImportedAt => OnMock.ImportedAt;

    /// <summary>Whether its examples are available on the mock of the version replayed.</summary>
    public bool IsImported() => ImportedAt is not null;

    /// <summary>
    /// The same import once the examples Microcks holds for the version replayed are <paramref name="held"/>: imported at
    /// <paramref name="at"/> when it holds every one of them; as it is otherwise, and once imported, never dated again.
    /// </summary>
    public ReplayImport CheckedAgainst(IEnumerable<ExampleOfOperation> held, DateTimeOffset at) =>
        IsImported() || !Selection.AllAmong(held) ? this : this with { OnMock = OnMock with { ImportedAt = at } };

    /// <summary>The same import, the last replay test read on the mock being <paramref name="test"/>.</summary>
    public ReplayImport TestedBy(ReplayTest test) => this with { OnMock = OnMock with { Test = test } };
}

/// <summary>
/// What became of a replay on the mock of the version replayed (FR-302): since when its examples are available there, none
/// while they are not; and the last replay test the team's CI launched against it, none while none was read.
/// </summary>
public sealed record ReplayOnMock(DateTimeOffset? ImportedAt, ReplayTest? Test)
{
    /// <summary>Nothing seen on the mock yet.</summary>
    public static ReplayOnMock None { get; } = new(null, null);
}
