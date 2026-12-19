namespace Foundry.Domain.Catalogue;

/// <summary>Where a replay stands (FR-302): its pull request, opened, and its examples, imported or not.</summary>
public sealed record ReplayProgress(ReplayOpening Opening, ReplayImport Import)
{
    /// <summary>Its pull request opened so, writing these examples, none imported yet.</summary>
    public static ReplayProgress Opened(ReplayOpening opening, ReplaySelection selection) => new(opening, ReplayImport.Of(selection));

    public ReplaySelection Selection => Import.Selection;

    public DateTimeOffset? ImportedAt => Import.ImportedAt;

    public bool IsImported() => Import.IsImported();

    /// <summary>The last replay test read on the mock of the version replayed; none while none was read.</summary>
    public ReplayTest? Test => Import.OnMock.Test;

    /// <summary>The same progress, the last replay test read being <paramref name="test"/>.</summary>
    public ReplayProgress TestedBy(ReplayTest test) => this with { Import = Import.TestedBy(test) };

    /// <summary>The same pull request, writing these examples now, none imported yet (Q2).</summary>
    public ReplayProgress Rewritten(ReplaySelection selection) => this with { Import = ReplayImport.Of(selection) };

    /// <summary>The same progress, its import checked against the examples Microcks holds at <paramref name="at"/>.</summary>
    public ReplayProgress ImportCheckedAgainst(IEnumerable<ExampleOfOperation> held, DateTimeOffset at) =>
        this with { Import = Import.CheckedAgainst(held, at) };
}
