using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IApiContractTextsGateway"/>: asks the published use cases of Test design (the text of the
/// contract read from Microcks) and of Contract governance (the operations it describes). The composition of the two
/// contexts lives here, never in a use case.
/// </summary>
public sealed class PublishedContractTexts(RetrieveImportedContractTextUseCase texts, DescribeContractOperationsUseCase descriptions)
    : IApiContractTextsGateway
{
    public ImportedContractText? TextOf(ApiIdentity api) => texts.Handle(new RetrieveImportedContractTextQuery(api));

    public ContractDescription? Operations(string content) => descriptions.Describe(content);
}
