using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the journal of the requests to join the team spaces (A2.10, principle 7), read with the roles in force, which close a request, and
/// appended, never rewritten. Everything about the requests is decided while nobody else decides on them, so that of two administrators who
/// answer at once the second is refused.
/// </summary>
public interface IJoinRequestJournalGateway
{
    /// <summary>The requests as they stand.</summary>
    Task<JoinRequests> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Records what <paramref name="decide"/> decides from the requests as they stand at that very moment. A refusal of it records nothing.</summary>
    Task RecordAsync(Func<JoinRequests, JoinEntry> decide, CancellationToken cancellationToken);

    /// <summary>
    /// The same for a request accepted: the only thing written is the decision, under its identifier, in the journal of the roles, which gives
    /// the role and closes the request at once. A role given directly is recorded before it, and then closes the request, or after it, and then stands.
    /// </summary>
    Task AcceptAsync(RoleDecisionId id, Func<JoinRequests, JoinAcceptance> decide, CancellationToken cancellationToken);
}
