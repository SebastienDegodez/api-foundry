using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Contract audits' port <see cref="IDeclaredRepositories"/> answered by Team context's <see cref="RetrieveDeclaredContractFilesUseCase"/>
/// (§11 Isolation): the repository a team space declared for its contracts, none before its setup.
/// </summary>
public sealed class TeamDeclaredRepositories(RetrieveDeclaredContractFilesUseCase declared) : IDeclaredRepositories
{
    public RepositoryName? DeclaredBy(TeamSpaceId teamSpaceId) => declared.Retrieve(teamSpaceId)?.Repository;
}
