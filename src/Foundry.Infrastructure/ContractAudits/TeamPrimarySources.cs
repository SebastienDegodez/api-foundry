using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The contract audits' port <see cref="IPrimarySources"/> answered by Team context's open host service
/// <see cref="RetrievePrimarySourceUseCase"/> (E1.19): the read is delegated to it.
/// </summary>
public sealed class TeamPrimarySources(RetrievePrimarySourceUseCase primary) : IPrimarySources
{
    public PrimarySource Of(TeamSpaceId teamSpaceId) => primary.Retrieve(teamSpaceId);
}
