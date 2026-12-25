namespace Foundry.Infrastructure.TeamContext;

/// <summary>Where the journal of the repositories of the team spaces keeps its lines (A2.8): a file the replicas share, or the database of the state.</summary>
internal interface IRepositoryLines
{
    /// <summary>Every line, in the order they were appended.</summary>
    Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Appends the line <paramref name="next"/> gives from those read while nobody else appends; none when it gives none.</summary>
    Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken);
}
