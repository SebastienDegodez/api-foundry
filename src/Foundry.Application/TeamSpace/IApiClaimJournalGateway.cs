using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: the journal of the claims on the APIs (A4.4, principle 7), read with the journals that give the APIs their owners, which close a
/// claim, and appended, never rewritten. Everything about the claims is decided while nobody else decides on them, so that of two
/// administrators who answer at once, or of an answer and a withdrawal, the second is refused.
/// </summary>
public interface IApiClaimJournalGateway
{
    /// <summary>The claims as they stand; fails with <see cref="ApiClaimsUnreadableException"/> when one of the journals cannot be read.</summary>
    Task<ApiClaims> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Records what <paramref name="decide"/> decides from the claims as they stand at that very moment, which it receives before it reads
    /// anything else. A refusal of it records nothing.
    /// </summary>
    Task RecordAsync(Func<ApiClaims, CancellationToken, Task<ApiClaimEntry>> decide, CancellationToken cancellationToken);

    /// <summary>
    /// The same for a claim validated: the only thing written is the decision, under its identifier and with the claim it answers, in the journal of the assignments,
    /// which gives the API and closes its claims at once. No API is assigned directly meanwhile, so <paramref name="decide"/> must not ask
    /// who owns one: it receives the assignments with the claims.
    /// </summary>
    Task ValidateAsync(ApiAssignmentDecisionId id, Func<ApiClaims, CancellationToken, Task<ApiClaimAnswer>> decide, CancellationToken cancellationToken);
}
