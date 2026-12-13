using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IDisabledAlgorithms"/> answered by Team context's open host service
/// <see cref="RetrieveDisabledAlgorithmsUseCase"/> (E1.12): the read is delegated to it.
/// </summary>
public sealed class TeamDisabledAlgorithms(RetrieveDisabledAlgorithmsUseCase disabled) : IDisabledAlgorithms
{
    public DisabledAlgorithms Of(TeamSpaceId teamSpaceId) => disabled.Handle(new RetrieveDisabledAlgorithmsQuery(teamSpaceId));
}
