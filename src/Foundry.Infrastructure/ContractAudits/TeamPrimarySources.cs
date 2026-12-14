using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The contract audits' port <see cref="IPrimarySources"/> answered by Team context's published <see cref="ITeamSpacePrimarySources"/>
/// (E1.19): the read is delegated to it.
/// </summary>
public sealed class TeamPrimarySources(ITeamSpacePrimarySources primary) : IPrimarySources
{
    public ValueTask<PrimarySource> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        primary.PrimarySourceOfAsync(teamSpaceId, cancellationToken);
}
