using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Ownership ports a scenario does not read: the generation of an uploaded contract never reaches the repository reads,
/// so a call to one of these doubles means the path under test is wrong, and it fails at once.
/// </summary>
internal sealed class UnreadRepositoryOwners : IRepositoryOwners
{
    public ApiOwner OwnerOf(RepositoryName repository) => throw new InvalidOperationException("not read on this path");
}

internal sealed class UnreadTeamRepositoryReads : ITeamRepositoryReads
{
    public AllowedRepositories SettingsOf(TeamSpaceId teamSpaceId) => throw new InvalidOperationException("not read on this path");

    public BoundRepositories BoundTo(TeamSpaceId teamSpaceId) => throw new InvalidOperationException("not read on this path");
}

internal sealed class UnreadRepositoryContracts : IRepositoryContractsGateway
{
    public ContractDocument? ContractAt(ContractLocation location) => throw new InvalidOperationException("not read on this path");
}

internal sealed class UnreadMicrocks : IMicrocksContractsGateway
{
    public IReadOnlyList<ImportedApi> ImportedApis() => throw new InvalidOperationException("not read on this path");

    public IReadOnlyList<ImportedApi> ServedApis() => throw new InvalidOperationException("not read on this path");

    public ContractDocument? ContractOf(ApiIdentity api) => throw new InvalidOperationException("not read on this path");
}
