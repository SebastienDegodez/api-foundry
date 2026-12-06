using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>Port: the APIs imported into Microcks and their contracts (read only).</summary>
public interface IMicrocksContractsGateway
{
    /// <summary>Every imported API; refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer.</summary>
    IReadOnlyList<ImportedApi> ImportedApis();

    /// <summary>The contract of this API; none when Microcks holds none; refused when it is not an OpenAPI contract.</summary>
    ContractDocument? ContractOf(ApiIdentity api);
}
