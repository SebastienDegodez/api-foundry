using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="NotifyConsumerTeamsUseCase"/> (FR-303, Q1): the services each team space declares as its own, so that
/// a service seen calling an operation tells which team to notify. Its adapter asks Team context's published
/// <c>ITeamSpaceServices</c>.
/// </summary>
public interface IConsumerTeamsGateway
{
    /// <summary>Every service declared, with its team spaces; none when no team space declares one.</summary>
    Task<ServiceTeams> DeclaredAsync(CancellationToken cancellationToken);

    /// <summary>Every subscription a team space declares to an API or one of its operations, dated; none when no team space declares one.</summary>
    Task<ApiSubscriptions> SubscribedAsync(CancellationToken cancellationToken);
}
