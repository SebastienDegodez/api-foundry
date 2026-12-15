using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The reads <see cref="TeamContracts.OfAsync"/> makes, each passed by the adapter as a delegate that takes the cancellation
/// token last: a read may throw <see cref="MicrocksUnavailableException"/> or <see cref="RepositoryUnavailableException"/>,
/// which names its source as unreached, or <see cref="ContractNotSupportedException"/>, which only skips the one contract it
/// names; and <see cref="TeamContracts.OfAsync"/> decides what each means.
/// </summary>
public sealed record TeamContractAsyncReads(
    Func<CancellationToken, ValueTask<IReadOnlyList<OwnedApi>>> Imported,
    Func<ApiIdentity, CancellationToken, ValueTask<ContractDocument?>> ContractOf,
    Func<TeamSpaceId, CancellationToken, ValueTask<DeclaredContractFiles?>> Declared,
    Func<RepositoryBranch, CancellationToken, ValueTask<RepositoryFiles?>> FilesOn,
    Func<RepositoryName, CancellationToken, ValueTask<ApiOwner>> OwnerOfRepository,
    Func<ContractLocation, CancellationToken, ValueTask<ContractDocument?>> ContractAt);
