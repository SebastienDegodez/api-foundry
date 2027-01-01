using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what Foundry read last in Microcks, kept where the instance keeps its state, so that the traffic is still counted while
/// Microcks does not answer, after a restart too.
/// </summary>
public interface IMicrocksLastReadingGateway
{
    /// <summary>Keeps these APIs in place of those read before; the contracts of the APIs that are no longer there go.</summary>
    Task KeepApisAsync(IReadOnlyList<ImportedApi> apis, CancellationToken cancellationToken);

    /// <summary>Keeps the contract of this API in place of the one read before.</summary>
    Task KeepContractAsync(ApiIdentity api, ContractDocument contract, CancellationToken cancellationToken);

    /// <summary>The APIs read last, each with what tells its owner and its labels; empty before a first reading.</summary>
    Task<IReadOnlyList<ImportedApi>> ApisAsync(CancellationToken cancellationToken);

    /// <summary>The contract of this API read last; none when none was.</summary>
    Task<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
