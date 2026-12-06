using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// No Microcks configured (<c>foundry.microcks.url</c> unset): its APIs cannot be read, so every read is
/// <see cref="MicrocksUnavailableException"/>; the other contract sources do not depend on it.
/// </summary>
public sealed class NoMicrocks : IMicrocksContractsGateway, IMicrocksServicesGateway
{
    public IReadOnlyList<ImportedApi> ImportedApis() => throw new MicrocksUnavailableException();

    public ContractDocument? ContractOf(ApiIdentity api) => throw new MicrocksUnavailableException();

    public MicrocksService? ServiceOf(ApiIdentity api) => throw new MicrocksUnavailableException();
}
