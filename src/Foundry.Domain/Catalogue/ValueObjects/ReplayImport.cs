namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a replay writes and what became of it in Microcks (FR-302, AC-03): its examples, and since when every one of them is
/// available on the mock of the version replayed, as the pass that first saw them dates it; none while they are not,
/// whatever its pull request became.
/// </summary>
public sealed record ReplayImport(ReplaySelection Selection, DateTimeOffset? ImportedAt)
{
    /// <summary>These examples, none imported yet.</summary>
    public static ReplayImport Of(ReplaySelection selection) => new(selection, null);

    /// <summary>Whether its examples are available on the mock of the version replayed.</summary>
    public bool IsImported() => ImportedAt is not null;

    /// <summary>
    /// The same import once the examples Microcks holds for the version replayed are <paramref name="held"/>: imported at
    /// <paramref name="at"/> when it holds every one of them; as it is otherwise, and once imported, never dated again.
    /// </summary>
    public ReplayImport CheckedAgainst(IEnumerable<ExampleOfOperation> held, DateTimeOffset at) =>
        IsImported() || !Selection.AllAmong(held) ? this : this with { ImportedAt = at };
}
