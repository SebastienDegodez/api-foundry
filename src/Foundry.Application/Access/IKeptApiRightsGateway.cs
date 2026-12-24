using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Port: the rights given on single APIs, as the administrators decided them (A2.2), only read.</summary>
public interface IKeptApiRightsGateway
{
    /// <summary>The rights the decisions of this team space give, in the order they were recorded.</summary>
    Task<ApiRights> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken);

    /// <summary>The rights given in every team space where one was decided.</summary>
    Task<IReadOnlyList<ApiRights>> ReadAllAsync(CancellationToken cancellationToken);
}
