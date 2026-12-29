using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Port: the APIs a person of these teams must not know to exist, as the catalogue tells them (A5.3, NFR-A02).</summary>
public interface IHiddenApis
{
    Task<HiddenApis> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}
