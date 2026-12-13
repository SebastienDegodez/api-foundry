using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IDeclaredContractFiles"/> answered by Team context's <see cref="RetrieveDeclaredContractFilesUseCase"/>
/// (§11 Isolation): the repository and files a team space declared as its contracts, none before its setup.
/// </summary>
public sealed class TeamDeclaredContractFiles(RetrieveDeclaredContractFilesUseCase declaredFiles) : IDeclaredContractFiles
{
    public DeclaredContractFiles? Of(TeamSpaceId teamSpaceId) => declaredFiles.Retrieve(teamSpaceId);
}
