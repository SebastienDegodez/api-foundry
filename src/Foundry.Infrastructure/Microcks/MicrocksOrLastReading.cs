using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Microcks as the counting of the traffic reads it: what it answers, else what Foundry read in it last, so that its outage
/// loses no call. A contract never read is one Microcks does not hold: the other APIs are still counted. Once Microcks has
/// not given its APIs, none of its contracts is asked until it gives them again: each would wait for its whole timeout.
/// </summary>
internal sealed class MicrocksOrLastReading(IMicrocksContractsGateway microcks, IMicrocksLastReadingGateway lastReading) : IMicrocksContractsGateway
{
    private volatile bool answers = true;

    public async ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await microcks.ImportedApisAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (MicrocksUnavailableException)
        {
            return [.. (await lastReading.ApisAsync(cancellationToken).ConfigureAwait(false)).Where(api => api.Protocol == ImportedApiProtocol.Rest)];
        }
    }

    public async ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken)
    {
        try
        {
            var served = await microcks.ServedApisAsync(cancellationToken).ConfigureAwait(false);
            answers = true;
            return served;
        }
        catch (MicrocksUnavailableException)
        {
            answers = false;
            return await lastReading.ApisAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            if (answers)
            {
                return await microcks.ContractOfAsync(api, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (MicrocksUnavailableException)
        {
            // The contract read last stands for it.
        }

        return await lastReading.ContractOfAsync(api, cancellationToken).ConfigureAwait(false);
    }
}
