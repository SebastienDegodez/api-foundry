using Foundry.Application.Shared.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewTrafficContractQuery"/> (E2.4, E1.10): the consolidation of the flow by Test design, its file
/// name, the SHA-256 of its document and the verdict of the checks of E1.10 on it, as before any delivery, its whole
/// document read for secrets. The preview is kept a short while by its digest
/// (<see cref="IPreviewedTrafficContractsGateway"/>), so that the download gives that very document; nothing else is
/// written.
/// </summary>
public sealed class PreviewTrafficContractUseCase(
    ITrafficContractConsolidation consolidation,
    IDeliveryChecks checks,
    IPreviewedTrafficContractsGateway previews)
{
    public TrafficContractPreview Preview(PreviewTrafficContractQuery query)
    {
        var contract = consolidation.Consolidate(new ConsolidateTrafficContractQuery(query.TeamSpaceId, query.Flow));
        var delivery = new TrafficContractDelivery(contract);
        string digest = ContractCorrections.Digest(contract.Document);
        previews.Keep(query.TeamSpaceId, digest, contract);
        return new TrafficContractPreview(contract, delivery.File(), digest, DeliveryVerdict.Of(checks.Check(delivery.Candidate()).ReadingItsContract()));
    }
}
