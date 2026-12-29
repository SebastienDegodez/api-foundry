using Foundry.Application.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AgentRights;

/// <summary>A catalogue where no team space owns an API.</summary>
internal sealed class NoSpaceApis : ISpaceApis
{
    public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ApiName>>([]);

    public Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<ApiName>>(new HashSet<ApiName>());
}
