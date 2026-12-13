using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Retrieves one contract of a team space as its source holds it now: the contract Microcks holds for that API when
/// Microcks still names it with that artifact; or the file at that path on the branch
/// <see cref="TeamContractSources.Main"/> of the team's repository, when an administrator bound that repository to
/// the team space and the team's contract pattern matches the path (§11 Isolation, deny by default); with the team
/// spaces its API belongs to (<see cref="ApiOwnership"/>). None when the source no longer holds it, or when the repository
/// does not answer; refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer, so that the
/// caller does not take a source out of reach for a contract gone. Reads only.
/// </summary>
public sealed class RetrieveTeamContractUseCase(
    ApiOwnership ownership,
    IMicrocksContractsGateway microcks,
    IDeclaredContractFiles declaredFiles,
    RepositoryDeclaration declaration,
    IRepositoryContractsGateway repositories)
{
    public LocatedTeamContract? Retrieve(RetrieveTeamContractQuery query) =>
        query.Source switch
        {
            TeamContract.Microcks => InMicrocks(query),
            TeamContract.Git => InRepository(query),
            _ => null,
        };

    private LocatedTeamContract? InMicrocks(RetrieveTeamContractQuery query)
    {
        try
        {
            return microcks.ContractOf(query.Api) is { } document && document.Name == query.Artifact
                ? new LocatedTeamContract(new TeamContract(TeamContract.Microcks, document.Name, document.Content, ownership.OfImported(query.Api)), null)
                : null;
        }
        catch (Exception unreadable) when (unreadable is ContractNotSupportedException or ImportedApiNotFoundException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private LocatedTeamContract? InRepository(RetrieveTeamContractQuery query) =>
        declaredFiles.Of(query.TeamSpaceId) is { } declared
        && declaration.MayRead(query.TeamSpaceId, declared.Repository)
        && declared.Files.Matches(query.Artifact)
            ? Read(declared, query.Artifact)
            : null;

    private LocatedTeamContract? Read(DeclaredContractFiles declared, string path)
    {
        var branch = new RepositoryBranch(declared.Repository, new BranchName(TeamContractSources.Main));
        try
        {
            return repositories.ContractAt(new ContractLocation(branch, new ContractPath(path))) is { } document
                ? new LocatedTeamContract(new TeamContract(TeamContract.Git, path, document.Content, ownership.OfRepository(declared.Repository)), branch)
                : null;
        }
        catch (RepositoryUnavailableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
