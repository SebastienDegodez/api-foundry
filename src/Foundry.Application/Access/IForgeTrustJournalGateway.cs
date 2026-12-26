using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the journal of the trusted forges (EP-007, principle 7), appended, never rewritten. One that cannot be read trusts nobody
/// (<see cref="TrustedForgesUnreadableException"/>).
/// </summary>
public interface IForgeTrustJournalGateway
{
    /// <summary>The organisations as the decisions tell them.</summary>
    Task<TrustedForges> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from the organisations as they stand while nobody else
    /// decides on them, so that of two administrators who declare one at once the second is refused. A refusal of it records nothing.
    /// </summary>
    Task RecordAsync(RoleDecisionId id, Func<TrustedForges, ForgeTrustDecision> decide, CancellationToken cancellationToken);
}
