using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the notices to the consumers kept for a team space (FR-303, Q3), as its Overview reads them.</summary>
public interface IKeptConsumerNoticesGateway
{
    /// <summary>The notices kept for this team space only (§11 Isolation), in the order they were kept; none before the first.</summary>
    Task<TeamNotices> NoticesOfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);
}
