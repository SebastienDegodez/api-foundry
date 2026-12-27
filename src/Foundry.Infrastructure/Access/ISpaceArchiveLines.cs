namespace Foundry.Infrastructure.Access;

/// <summary>Where the journal of the archived team spaces keeps its lines (A2.2): a file the replicas share, or the database of the state.</summary>
internal interface ISpaceArchiveLines
{
    /// <summary>Every line, in the order they were appended.</summary>
    Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Appends the line <paramref name="next"/> gives from those read while nobody else appends, nor assigns an API; none when it gives none.
    /// </summary>
    /// <exception cref="UnreadAssignmentsException">The lines of the assignments cannot be read.</exception>
    Task AppendAsync(string id, Func<KeptArchiveLines, string?> next, CancellationToken cancellationToken);

    /// <summary>The same, from the lines of the archives alone, those of the assignments being neither read nor held.</summary>
    Task AppendAloneAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken);
}

/// <summary>The lines of the archives and those of the assignments of the APIs, in the order they were appended.</summary>
internal sealed record KeptArchiveLines(IReadOnlyList<string> Archives, IReadOnlyList<string> Assignments);

/// <summary>The lines of the assignments cannot be read, those of the archives being no part of it.</summary>
internal sealed class UnreadAssignmentsException(Exception cause) : Exception(cause.Message, cause);
