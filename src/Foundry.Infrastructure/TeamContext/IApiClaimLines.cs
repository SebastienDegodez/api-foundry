namespace Foundry.Infrastructure.TeamContext;

/// <summary>Where the journal of the claims on the APIs keeps its lines (A4.4): a file the replicas share, or the database of the state.</summary>
internal interface IApiClaimLines
{
    /// <summary>Every line of the claims and of the assignments.</summary>
    Task<KeptClaimLines> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Appends the line <paramref name="next"/> gives from those read while nobody else decides on a claim.</summary>
    Task AppendAsync(Func<KeptClaimLines, CancellationToken, Task<string>> next, CancellationToken cancellationToken);

    /// <summary>
    /// The same, for the decision that assigns an API: its line joins those of the assignments, under this identifier, and no other is
    /// written; no API is assigned directly meanwhile either.
    /// </summary>
    Task AssignAsync(string id, Func<KeptClaimLines, CancellationToken, Task<string>> next, CancellationToken cancellationToken);
}

/// <summary>The lines of the claims and those of the assignments, in the order they were appended.</summary>
internal sealed record KeptClaimLines(IReadOnlyList<string> Claims, IReadOnlyList<string> Assignments);
