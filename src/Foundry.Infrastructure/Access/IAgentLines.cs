namespace Foundry.Infrastructure.Access;

/// <summary>Where the journal of the agents keeps its lines (A6.5): a file the replicas share, or the database of the state.</summary>
internal interface IAgentLines
{
    /// <summary>Every line, in the order they were appended.</summary>
    Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Appends the line <paramref name="next"/> gives from those read while nobody else appends; nothing when it gives none.</summary>
    Task AppendAsync(Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken);
}
