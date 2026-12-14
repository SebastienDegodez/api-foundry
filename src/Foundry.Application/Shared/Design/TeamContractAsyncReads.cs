using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// The async twin of <see cref="TeamContractReads"/>: the reads <see cref="TeamContracts.OfAsync"/> makes, each passed by the
/// adapter as a delegate that takes the cancellation token last. The owner of a repository is a pure lookup and stays
/// synchronous. The failures mean what they mean for <see cref="TeamContractReads"/>.
/// </summary>
public sealed record TeamContractAsyncReads(
    Func<CancellationToken, ValueTask<IReadOnlyList<OwnedApi>>> Imported,
    Func<ApiIdentity, CancellationToken, ValueTask<ContractDocument?>> ContractOf,
    Func<TeamSpaceId, CancellationToken, ValueTask<DeclaredContractFiles?>> Declared,
    Func<RepositoryBranch, CancellationToken, ValueTask<RepositoryFiles?>> FilesOn,
    Func<RepositoryName, ApiOwner> OwnerOfRepository,
    Func<ContractLocation, CancellationToken, ValueTask<ContractDocument?>> ContractAt);
