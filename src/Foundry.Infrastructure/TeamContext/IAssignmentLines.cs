namespace Foundry.Infrastructure.TeamContext;

/// <summary>Where the journal of the assignments of the APIs keeps its lines (A4.1): a file the replicas share, or the database of the state.</summary>
internal interface IAssignmentLines
{
    /// <summary>Every line, in the order they were appended.</summary>
    Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Appends the line <paramref name="next"/> gives from those read while nobody else appends; none when it gives none.</summary>
    Task AppendAsync(string id, Func<IReadOnlyList<string>, CancellationToken, Task<string?>> next, CancellationToken cancellationToken);
}
