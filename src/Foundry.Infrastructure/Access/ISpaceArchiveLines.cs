namespace Foundry.Infrastructure.Access;

/// <summary>Where the journal of the archived team spaces keeps its lines (A2.2): a file the replicas share, or the database of the state.</summary>
internal interface ISpaceArchiveLines
{
    /// <summary>Every line, in the order they were appended.</summary>
    Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Appends the line <paramref name="next"/> gives from those read while nobody else appends, nor assigns an API; none when it gives none.
    /// </summary>
    Task AppendAsync(string id, Func<KeptArchiveLines, string?> next, CancellationToken cancellationToken);
}

/// <summary>The lines of the archives and those of the assignments of the APIs, in the order they were appended.</summary>
internal sealed record KeptArchiveLines(IReadOnlyList<string> Archives, IReadOnlyList<string> Assignments);
