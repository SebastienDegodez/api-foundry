using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="DownloadTrafficContractQuery"/> (E2.4, E1.10): the file is the document of the preview the person
/// read, kept by its digest, whatever the traffic received or forgotten since; a preview no longer kept (past its time,
/// pushed out by newer ones, never made, or another team space's) is refused with
/// <see cref="TrafficContractOutdatedException"/>. The document must have an operation
/// (<see cref="TrafficContractEmptyException"/>) and pass the checks of E1.10, its whole text read for secrets
/// (<c>DeliveryBlocked</c>). Nothing is written.
/// </summary>
public sealed class DownloadTrafficContractUseCase(IPreviewedTrafficContractsGateway previews, IDeliveryChecks checks)
{
    public TrafficContractFile Download(DownloadTrafficContractQuery query)
    {
        var contract = previews.Previewed(query.TeamSpaceId, query.Previewed) ?? throw new TrafficContractOutdatedException(query.Flow);
        if (contract.Empty)
        {
            throw new TrafficContractEmptyException(query.Flow);
        }

        var delivery = new TrafficContractDelivery(contract);
        delivery.Candidate().CheckedWholeWith(checks);
        return new TrafficContractFile(delivery.File(), contract.Document);
    }
}
