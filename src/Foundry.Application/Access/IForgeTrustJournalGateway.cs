using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the journal of the trusted forges (EP-007, principle 7), appended, never rewritten. Whoever only reads it holds
/// <see cref="ITrustedForgesGateway"/>.
/// </summary>
public interface IForgeTrustJournalGateway : ITrustedForgesGateway
{
    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from the organisations as they stand while nobody else
    /// decides on them, so that of two administrators who declare one at once the second is refused. A refusal of it records nothing.
    /// </summary>
    Task RecordAsync(RoleDecisionId id, Func<TrustedForges, ForgeTrustDecision> decide, CancellationToken cancellationToken);
}
