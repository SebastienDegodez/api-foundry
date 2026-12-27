namespace Foundry.Infrastructure.TeamContext;

/// <summary>Where the journal of the validation by another team keeps its lines (A4.7): a file the replicas share, or the database of the state.</summary>
internal interface IOtherTeamValidationLines
{
    /// <summary>Every line, in the order they were appended.</summary>
    Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Appends, for the decision of this identifier, the line <paramref name="next"/> gives from those read while nobody else appends, nor
    /// decides on a claim (<see cref="IApiClaimLines"/>); nothing when it gives none.
    /// </summary>
    Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken);
}
