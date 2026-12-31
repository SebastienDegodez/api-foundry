using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Port: the names of the APIs private to teams other than a team space, which it must not learn the existence of (A5.3, NFR-A02).</summary>
public interface IPrivateApis
{
    Task<IReadOnlySet<ApiName>> PrivateToOthersThanAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);
}
