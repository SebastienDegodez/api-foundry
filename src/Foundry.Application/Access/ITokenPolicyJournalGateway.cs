using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Port: the journal of the policy of the personal tokens (A6.2, principle 7), read, and appended, never rewritten.</summary>
public interface ITokenPolicyJournalGateway : IKeptTokenPolicyGateway
{
    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from the policy as it stands while nobody else decides on it;
    /// nothing when it decides nothing.
    /// </summary>
    Task RecordAsync(RoleDecisionId id, Func<TokenPolicies, TokenPolicyDecision?> decide, CancellationToken cancellationToken);
}
