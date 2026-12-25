using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="ITeamContractSources"/>: reads Microcks, the team's declared files and its repository, then
/// hands the reads to the pure statics of <see cref="TeamContracts"/>, which decide. Owns no rule itself.
/// </summary>
internal sealed class TeamContractSourcesReader(
    IOwnedApis ownership,
    IMicrocksContractsGateway microcks,
    IDeclaredContractFiles declaredFiles,
    ITeamRepositoryBindings bindings,
    IRepositoryContractFilesGateway files,
    IRepositoryContractsGateway repositories) : ITeamContractSources
{
    public ValueTask<RepositoryContract?> AtAsync(TeamSpaceId teamSpaceId, string path, CancellationToken cancellationToken) =>
        TeamContracts.AtAsync(teamSpaceId, AsyncReads(), bindings.CoversAsync, path, cancellationToken);

    public ValueTask<TeamContracts> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        TeamContracts.OfAsync(teamSpaceId, AsyncReads(), bindings.CoversAsync, cancellationToken);

    private TeamContractAsyncReads AsyncReads() =>
        new(ownership.ImportedAsync, microcks.ContractOfAsync, declaredFiles.OfAsync, files.FilesOnAsync, ownership.OfRepositoryAsync, repositories.ContractAtAsync);
}
