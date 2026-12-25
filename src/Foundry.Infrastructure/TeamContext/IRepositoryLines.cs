namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Where the journal of the repositories of the team spaces keeps its lines (A2.8): a file the replicas share, or the database of the
/// state. The same place keeps those of the APIs assigned to them, so that whoever reads the ones never misses the others (A4.1).
/// </summary>
internal interface IRepositoryLines
{
    /// <summary>The lines of the journal of the assignments of the APIs, kept beside these.</summary>
    IAssignmentLines Assignments { get; }

    /// <summary>Every line, in the order they were appended.</summary>
    Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Appends the line <paramref name="next"/> gives from those read while nobody else appends; none when it gives none.</summary>
    Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken);
}
