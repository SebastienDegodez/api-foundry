using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IApiContractTextsGateway"/>: asks the published query of Test design (the text of the contract read
/// from Microcks, translated into the text Catalogue reads) and the published use case of Contract governance (the operations
/// it describes). The composition of the two contexts lives here, never in a use case.
/// </summary>
internal sealed class PublishedContractTexts(IDesignImportedContractTexts texts, DescribeContractOperationsUseCase descriptions)
    : IApiContractTextsGateway
{
    public ImportedContractText? TextOf(ApiIdentity api) =>
        texts.TextOf(api) is { } published ? new ImportedContractText(published.Artifact, published.Content) : null;

    public ContractDescription? Operations(string content) => descriptions.Describe(content);
}
