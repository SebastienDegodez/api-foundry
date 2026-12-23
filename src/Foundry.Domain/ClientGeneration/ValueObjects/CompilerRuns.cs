namespace Foundry.Domain.ClientGeneration;

/// <summary>The two compilations of the consumer's code a migration compares: against their client, then against the client of the version aimed at (FR-505).</summary>
public sealed record CompilerRuns(CompilerRun Before, CompilerRun After)
{
    /// <summary>What only the version aimed at breaks, by line, in the order of the files: a line that already failed the same way is not of the migration.</summary>
    internal IEnumerable<IGrouping<SourceLine, CompilerFinding>> Broken() => After.Since(Before)
        .GroupBy(finding => finding.Line)
        .OrderBy(line => line.Key.File.Value, StringComparer.Ordinal).ThenBy(line => line.Key.Number);

    /// <summary>What either compilation did not read to the end, by path.</summary>
    internal IReadOnlyList<UnreadPlace> Unread() => [.. Before.Unread.Union(After.Unread).OrderBy(place => place.Path.Value, StringComparer.Ordinal).ThenBy(place => place.Framework, StringComparer.Ordinal)];

    /// <summary>How many lines did not compile before the migration.</summary>
    internal int AlreadyFailing() => Before.Findings.Select(finding => finding.Line).Distinct().Count();
}
