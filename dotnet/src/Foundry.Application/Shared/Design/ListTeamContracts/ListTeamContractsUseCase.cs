using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Lists the contracts Test design finds for a team space: those imported into Microcks, with their owner, and those of
/// the repository the team declared and its administrator bound to it (§11 Isolation). A source that does not answer is
/// named, never an error: the others are listed.
/// </summary>
public sealed class ListTeamContractsUseCase(
    ApiOwnership ownership,
    IMicrocksContractsGateway microcks,
    RetrieveDeclaredContractFilesUseCase declaredFiles,
    RepositoryDeclaration declaration,
    IRepositoryContractFilesGateway files,
    IRepositoryContractsGateway repositories)
{
    /// <summary>The branch the contracts are read on.</summary>
    public const string Main = "main";

    public TeamContracts List(TeamSpaceId teamSpaceId)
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
        declaredFiles.Retrieve(teamSpaceId) is { } declared && declaration.MayRead(teamSpaceId, declared.Repository) ? declared : null;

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
