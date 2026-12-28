using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;


namespace Foundry.Application.TeamSpace;

/// <summary>
/// Finds the files of a branch the pattern matches, in the forge's order (E5.6). A repository outside the team space's
/// binding is refused with <see cref="RepositoryNotReachedException"/> before the forge is asked, exactly as one the forge
/// does not reach, so the answer never tells whether another team's repository exists (§11 Isolation).
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class FindRepositoryContractsUseCase(IBranchFiles files, ITeamBindings bindings, IUserAuthorization user)
{
    public async ValueTask<FoundContractsViewModel> FindAsync(FindRepositoryContractsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var repository = query.Branch.Repository;
        if (!(await bindings.RepositoriesOfAsync(query.TeamSpaceId, cancellationToken)).Covers(repository))
        {
            throw new RepositoryNotReachedException(repository);
        }
        var listed = await files.FilesOnAsync(query.Branch, cancellationToken) ?? throw new RepositoryNotReachedException(repository);
        var contracts = listed.Paths.Where(query.ContractFiles.Matches).ToList();
        return new FoundContractsViewModel(contracts.Count, contracts, listed.Truncated);
    }
}
