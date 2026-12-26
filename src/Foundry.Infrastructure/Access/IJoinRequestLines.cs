using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>Where the journal of the requests to join the team spaces keeps its lines (A2.10): a file the replicas share, or the database of the state.</summary>
internal interface IJoinRequestLines
{
    /// <summary>Every line of the requests and of the roles.</summary>
    Task<KeptJoinLines> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Appends the line <paramref name="next"/> gives from those read while nobody else decides on a request.</summary>
    Task AppendAsync(Func<KeptJoinLines, string> next, CancellationToken cancellationToken);

    /// <summary>
    /// The same, for the decision that gives a role: its line joins those of the roles, under this identifier, and no other is written; no role is
    /// given directly meanwhile either.
    /// </summary>
    Task GiveAsync(RoleDecisionId id, Func<KeptJoinLines, JoinAcceptance> next, CancellationToken cancellationToken);
}

/// <summary>The lines of the requests and those of the roles, in the order they were appended.</summary>
internal sealed record KeptJoinLines(IReadOnlyList<string> Requests, IReadOnlyList<string> Roles);
