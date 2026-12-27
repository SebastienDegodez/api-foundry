using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The claims on the APIs, but those on the APIs deleted from the catalogue now (A2.9): such a claim waits for nobody, is neither answered
/// nor taken back, and waits again once its API is restored. What <paramref name="claims"/> records stays whole.
/// </summary>
internal sealed class ClaimsWithoutDeletedApis(IApiClaimJournalGateway claims, IDeletedApis deletions) : IApiClaimJournalGateway
{
    public async Task<ApiClaims> ReadAsync(CancellationToken cancellationToken) => await KnownAsync(await claims.ReadAsync(cancellationToken), cancellationToken);

    public Task RecordAsync(Func<ApiClaims, CancellationToken, Task<ApiClaimEntry>> decide, CancellationToken cancellationToken) =>
        claims.RecordAsync(async (held, token) => await decide(await KnownAsync(held, token), token), cancellationToken);

    public Task ValidateAsync(ApiAssignmentDecisionId id, Func<ApiClaims, CancellationToken, Task<ApiClaimAnswer>> decide, CancellationToken cancellationToken) =>
        claims.ValidateAsync(id, async (held, token) => await decide(await KnownAsync(held, token), token), cancellationToken);

    private async Task<ApiClaims> KnownAsync(ApiClaims held, CancellationToken cancellationToken) => held.Without(await deletions.DeletedAsync(cancellationToken));
}
