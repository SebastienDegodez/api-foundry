using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpacePrimarySources"/>: the source a team space holds as primary for its contracts
/// (E1.19). No entry point: the downstream adapter of Contract audits calls it through the interface.
/// </summary>
public sealed class TeamSpacePrimarySources(ITeamContractSourcesGateway sources) : ITeamSpacePrimarySources
{
    public PrimarySource PrimarySourceOf(TeamSpaceId teamSpaceId) => sources.PrimarySource(teamSpaceId);

    public ValueTask<PrimarySource> PrimarySourceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        sources.PrimarySourceAsync(teamSpaceId, cancellationToken);
}
