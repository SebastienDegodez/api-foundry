using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Contract audits' port <see cref="IDeclaredRepositories"/> answered by Team context's published <see cref="ITeamSpaceContracts"/>
/// (§11 Isolation): the repository a team space declared for its contracts, none before its setup.
/// </summary>
public sealed class TeamDeclaredRepositories(ITeamSpaceContracts contracts) : IDeclaredRepositories
{
    public RepositoryName? DeclaredBy(TeamSpaceId teamSpaceId) => contracts.DeclaredFilesOf(teamSpaceId)?.Repository;
}
