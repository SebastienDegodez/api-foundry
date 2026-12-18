using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="NotifyConsumerTeamsUseCase"/> (FR-303, Q3): where the notices to the consumers are kept, in the team
/// space of each consumer team, appended, never rewritten.
/// </summary>
public interface IConsumerNoticesGateway : IKeptConsumerNoticesGateway
{
    /// <summary>Keeps this notice in the team space of this team.</summary>
    Task AddAsync(TeamSpaceId teamSpace, ConsumerNotice notice, CancellationToken cancellationToken);
}
