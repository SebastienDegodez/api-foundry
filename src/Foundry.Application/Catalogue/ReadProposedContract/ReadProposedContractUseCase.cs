#pragma warning disable CS9113, CA1822 // DISTILL skeleton: DELIVER reads the internal view of the catalogue.
namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadProposedContractQuery"/> (EP-001-S15, FR-107): the proposed contract of an API without contract
/// as the last pass kept it; never a team space nor Microcks.
/// </summary>
public sealed class ReadProposedContractUseCase(ICatalogueStoreGateway store)
{
    public ProposedApiContractViewModel Handle(ReadProposedContractQuery query) => new(null, null, null, []);
}
