using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IWholeTeamContractSources"/>: reads Microcks, the team's declared files and its repository, then
/// hands the reads to the pure statics of <see cref="TeamContracts"/>, which decide. Owns no rule itself.
/// </summary>
internal sealed class TeamContractSourcesReader(
    IContractOwners ownership,
    IMicrocksContractsGateway microcks,
    IDeclaredContractFiles declaredFiles,
    ITeamRepositoryBindings bindings,
    IRepositoryContractFilesGateway files,
    IRepositoryContractsGateway repositories) : IWholeTeamContractSources
{
    public ValueTask<RepositoryContract?> AtAsync(TeamSpaceId teamSpaceId, string path, CancellationToken cancellationToken) =>
        TeamContracts.AtAsync(teamSpaceId, AsyncReads(), bindings.CoversAsync, path, cancellationToken);

    public async ValueTask<TeamContracts> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await TeamContracts.OfAsync(teamSpaceId, AsyncReads(), await ownership.AssignedAsync(cancellationToken), bindings.CoversAsync, cancellationToken);

    private TeamContractAsyncReads AsyncReads() =>
        new(ownership.ImportedAsync, microcks.ContractOfAsync, declaredFiles.OfAsync, files.FilesOnAsync, ownership.OfRepositoryAsync, repositories.ContractAtAsync);
}
