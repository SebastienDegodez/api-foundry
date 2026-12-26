namespace Foundry.Infrastructure.Access;

/// <summary>Where the journal of the trusted forges keeps its lines (EP-007): a file the replicas share, or the database of the state.</summary>
internal interface IForgeTrustLines
{
    /// <summary>Every line, in the order they were appended.</summary>
    Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Appends, for the decision of this identifier, the line <paramref name="next"/> gives from those read while nobody else appends.</summary>
    Task AppendAsync(string id, Func<IReadOnlyList<string>, string> next, CancellationToken cancellationToken);
}
