using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>The scenarios where no API is private: every one is seen by every team.</summary>
internal sealed class NoHiddenApis : IHiddenApis, IUnlistedApis, IPrivateApis
{
    Task<HiddenApis> IHiddenApis.HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        Task.FromResult(new HiddenApis(new HashSet<ApiName>()));

    public Task<IReadOnlySet<ApiName>> PrivateToOthersThanAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<ApiName>>(new HashSet<ApiName>());

    Task<IReadOnlySet<ApiName>> IUnlistedApis.HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<ApiName>>(new HashSet<ApiName>());
}
