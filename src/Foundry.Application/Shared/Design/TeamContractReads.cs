using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// The reads <see cref="TeamContracts.Of"/> makes, each passed by the adapter as a delegate: a read may throw
/// <see cref="MicrocksUnavailableException"/> or <see cref="RepositoryUnavailableException"/>, which names its source as
/// unreached, or <see cref="ContractNotSupportedException"/>, which only skips the one contract it names; and
/// <see cref="TeamContracts.Of"/> decides what each means.
/// </summary>
public sealed record TeamContractReads(
    Func<IReadOnlyList<OwnedApi>> Imported,
    Func<ApiIdentity, ContractDocument?> ContractOf,
    Func<TeamSpaceId, DeclaredContractFiles?> Declared,
    Func<RepositoryBranch, RepositoryFiles?> FilesOn,
    Func<RepositoryName, ApiOwner> OwnerOfRepository,
    Func<ContractLocation, ContractDocument?> ContractAt);
