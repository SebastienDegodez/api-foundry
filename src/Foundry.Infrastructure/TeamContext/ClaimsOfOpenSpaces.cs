using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The claims on the APIs, those a team space made before it was archived closed for good (A2.2): they wait for nobody, are neither answered
/// nor taken back, and do not come back once it is restored. What <paramref name="claims"/> records stays whole.
/// </summary>
internal sealed class ClaimsOfOpenSpaces(IApiClaimJournalGateway claims, IArchivedSpaces archives) : IApiClaimJournalGateway
{
    public async Task<ApiClaims> ReadAsync(CancellationToken cancellationToken) => await KnownAsync(await claims.ReadAsync(cancellationToken), cancellationToken);

    public Task RecordAsync(Func<ApiClaims, CancellationToken, Task<ApiClaimEntry>> decide, CancellationToken cancellationToken) =>
        claims.RecordAsync(async (held, token) => await decide(await KnownAsync(held, token), token), cancellationToken);

    public Task ValidateAsync(ApiAssignmentDecisionId id, Func<ApiClaims, CancellationToken, Task<ApiClaimAnswer>> decide, CancellationToken cancellationToken) =>
        claims.ValidateAsync(id, async (held, token) => await decide(await KnownAsync(held, token), token), cancellationToken);

    private async Task<ApiClaims> KnownAsync(ApiClaims held, CancellationToken cancellationToken) => held.Archiving(await archives.ReadAsync(cancellationToken));
}
