using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="KeepMicrocksReadingCommand"/>: keeps the APIs Microcks holds and the contract of each REST one, so that the
/// traffic is counted without it. A Microcks that does not answer leaves the last reading as it is; so does one contract it
/// does not give, which keeps none of the others from being read.
/// </summary>
public sealed class KeepMicrocksReadingUseCase(IMicrocksContractsGateway microcks, IMicrocksLastReadingGateway lastReading)
{
    public async Task HandleAsync(KeepMicrocksReadingCommand command, CancellationToken cancellationToken)
    {
        IReadOnlyList<ImportedApi> apis;
        try
        {
            apis = await microcks.ServedApisAsync(cancellationToken);
        }
        catch (MicrocksUnavailableException)
        {
            return;
        }

        await lastReading.KeepApisAsync(apis, cancellationToken);
        foreach (var api in apis.Where(api => api.Protocol == ImportedApiProtocol.Rest))
        {
            await KeepContractAsync(api.Api, cancellationToken);
        }
    }

    private async Task KeepContractAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            if (await microcks.ContractOfAsync(api, cancellationToken) is { } contract)
            {
                await lastReading.KeepContractAsync(api, contract, cancellationToken);
            }
        }
        catch (Exception unread) when (unread is MicrocksUnavailableException or ContractNotSupportedException)
        {
            // The contract read before stays.
        }
    }
}
