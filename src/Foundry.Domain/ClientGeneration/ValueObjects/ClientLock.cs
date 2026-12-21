using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What Foundry reads of the lock Kiota writes beside a client, <c>kiota-lock.json</c> (FR-405, EP-004-S04 Q4): the place
/// of the contract, which names its version, and the filters of the generation. Foundry never writes it.
/// </summary>
public sealed record ClientLock(string ContractLocation, GenerationFilters Filters)
{
    /// <summary>
    /// The version of the API the lock of <paramref name="client"/> fixes; refused with
    /// <see cref="ClientLockNotFromFoundryException"/> when its contract is not one Foundry served.
    /// </summary>
    public ApiVersion VersionOf(ClientName client)
    {
        ArgumentNullException.ThrowIfNull(client);
        return ContractFile.VersionIn(client, ContractLocation) ?? throw new ClientLockNotFromFoundryException(client.LockFile);
    }
}
