using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: the claims of the team spaces on the APIs (A4.4), read with the journals that give the APIs their owners, which close a claim.</summary>
public interface IKeptApiClaimsGateway
{
    /// <summary>The claims as they stand; fails with <see cref="ApiClaimsUnreadableException"/> when one of the journals cannot be read.</summary>
    Task<ApiClaims> ReadAsync(CancellationToken cancellationToken);
}
