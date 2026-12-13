using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// The contracts of a team space from its declared repository and from Microcks, under the API ownership rule (§11
/// Isolation), reused by the Design classes and the published query <c>ListTeamContractsUseCase</c>. The contracts
/// Test design finds: those imported into Microcks, with their owner, and those of the repository the team declared and
/// its administrator bound to it. A source that does not answer is named, never an error: the others are listed.
/// </summary>
public sealed class TeamContractSources(
    ApiOwnership ownership,
    IMicrocksContractsGateway microcks,
    IDeclaredContractFiles declaredFiles,
    RepositoryDeclaration declaration,
    IRepositoryContractFilesGateway files,
    IRepositoryContractsGateway repositories)
{
    /// <summary>The branch the contracts are read on.</summary>
    public const string Main = "main";

    /// <summary>The contracts of the team space, and the sources that did not answer, with the repository it declared.</summary>
    public TeamContracts Of(TeamSpaceId teamSpaceId)
    {
        var contracts = new List<TeamContract>();
        var unreached = new List<string>();
        try
        {
            contracts.AddRange(InMicrocks());
        }
        catch (MicrocksUnavailableException)
        {
            unreached.Add(TeamContract.Microcks);
        }
        DeclaredContractFiles? declared = null;
        try
        {
            declared = Readable(teamSpaceId);
            contracts.AddRange(declared is null ? [] : ContractFiles(declared));
        }
        catch (RepositoryUnavailableException)
        {
            unreached.Add(TeamContract.Git);
            declared = null;
        }
        return new TeamContracts(contracts, unreached, declared?.Repository);
    }

    private List<TeamContract> InMicrocks() => [.. ownership.Imported().SelectMany(ImportedContract)];

    private IEnumerable<TeamContract> ImportedContract(OwnedApi api)
    {
        try
        {
            return microcks.ContractOf(api.Api) is { } document
                ? [new TeamContract(TeamContract.Microcks, document.Name, document.Content, api.Owner)]
                : [];
        }
        catch (ContractNotSupportedException)
        {
            return [];
        }
    }

    private DeclaredContractFiles? Readable(TeamSpaceId teamSpaceId) =>
        declaredFiles.Of(teamSpaceId) is { } declared && declaration.MayRead(teamSpaceId, declared.Repository) ? declared : null;

    private List<TeamContract> ContractFiles(DeclaredContractFiles declared)
    {
        var branch = new RepositoryBranch(declared.Repository, new BranchName(Main));
        var paths = files.FilesOn(branch)?.Paths ?? [];
        var owner = ownership.OfRepository(declared.Repository);
        return [.. paths.Where(declared.Files.Matches).Select(path => Read(new ContractLocation(branch, new ContractPath(path)), owner)).OfType<TeamContract>()];
    }

    private TeamContract? Read(ContractLocation location, ApiOwner owner) =>
        repositories.ContractAt(location) is { } document ? new TeamContract(TeamContract.Git, location.Path.Value, document.Content, owner) : null;
}
