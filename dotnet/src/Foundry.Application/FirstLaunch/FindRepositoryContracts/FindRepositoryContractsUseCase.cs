using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.FirstLaunch;

/// <summary>
/// Finds the files of a branch the pattern matches, in the forge's order (E5.6). A repository outside the team space's
/// binding is refused with <see cref="RepositoryNotReachedException"/> before the forge is asked, exactly as one the forge
/// does not reach, so the answer never tells whether another team's repository exists (§11 Isolation).
/// </summary>
public sealed class FindRepositoryContractsUseCase(IRepositoryContractFilesGateway files, RepositoryDeclaration declaration)
{
    public FoundContractsViewModel Find(FindRepositoryContractsQuery query)
    {
        var repository = query.Branch.Repository;
        if (!declaration.MayRead(query.TeamSpaceId, repository))
        {
            throw new RepositoryNotReachedException(repository);
        }
        var listed = files.FilesOn(query.Branch) ?? throw new RepositoryNotReachedException(repository);
        var contracts = listed.Paths.Where(query.ContractFiles.Matches).ToList();
        return new FoundContractsViewModel(contracts.Count, contracts, listed.Truncated);
    }
}
