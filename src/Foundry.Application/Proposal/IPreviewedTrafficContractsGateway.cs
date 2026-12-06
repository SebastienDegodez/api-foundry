using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Gateway: « Keep this previewed contract a short while. » The contracts consolidated from traffic that a person previewed
/// (E2.4, E1.10), kept by the digest of their document, so that the download gives the very document read even when the
/// traffic moved or was forgotten since (§11 Innocuité: the exchange log is bounded). Each team space sees only its own (§11
/// Isolation); a preview kept past its time, or pushed out by newer ones, is no longer there.
/// </summary>
public interface IPreviewedTrafficContractsGateway
{
    void Keep(TeamSpaceId teamSpaceId, string digest, ConsolidatedContractViewModel contract);

    ConsolidatedContractViewModel? Previewed(TeamSpaceId teamSpaceId, string digest);
}
