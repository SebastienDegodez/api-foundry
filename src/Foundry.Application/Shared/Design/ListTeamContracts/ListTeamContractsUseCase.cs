using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Lists the contracts Test design finds for a team space: those imported into Microcks, with their owner, and those of
/// the repository the team declared and its administrator bound to it (§11 Isolation). A source that does not answer is
/// named, never an error: the others are listed.
/// </summary>
public sealed class ListTeamContractsUseCase(ITeamContractSources sources)
{
    public TeamContracts List(TeamSpaceId teamSpaceId) => sources.Of(teamSpaceId);
}
