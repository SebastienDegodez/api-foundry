using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: the source a team space holds as primary for its contracts, Microcks or its repository (E1.19), read by the owned
/// audits and the contract source listing. Those read no source designation themselves: the composition root answers them
/// through Team context's published <c>ITeamSpacePrimarySources</c>. Holds only the read they make.
/// </summary>
public interface IPrimarySources
{
    ValueTask<PrimarySource> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
