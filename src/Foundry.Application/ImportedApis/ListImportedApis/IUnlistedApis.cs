using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ImportedApis;

/// <summary>Port: the names of the APIs a person of these teams must not know to exist, as the catalogue tells them (A5.3, NFR-A02).</summary>
public interface IUnlistedApis
{
    Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}
