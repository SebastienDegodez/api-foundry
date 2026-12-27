using Foundry.Application.ContractScores;
using Foundry.Application.Design.Published;
using Foundry.Domain.ContractScores;
using Foundry.Domain.Design;
using Foundry.Infrastructure.OpenApi;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// Reads what the score of a contract judges in an OpenAPI 3.x document (Anti-Corruption Layer), behind
/// <see cref="ContractGuard"/> as every contract: the words of its operations, its fields and parameters
/// (<see cref="DeclaredFields"/>) and the examples of the requests and responses of its operations
/// (<see cref="DeclaredExamples"/>). No criterion is applied here.
/// </summary>
internal sealed class OpenApiContractReadings : IContractReadingsGateway
{
    public ContractToScore? Read(string content, CancellationToken cancellationToken)
    {
        var document = new ContractDocument("contract", content);
        try
        {
            return Read(OpenApiContractReader.Parsed(document, ContractGuard.Guarded(document)), cancellationToken);
        }
        catch (ContractNotSupportedException)
        {
            return null;
        }
    }

    private static ContractToScore Read(OpenApiDocument api, CancellationToken cancellationToken)
    {
        var operations = api.Paths.Values.Select(item => item?.Operations).OfType<Dictionary<HttpMethod, OpenApiOperation>>().SelectMany(item => item.Values).ToList();
        return new ContractToScore(
            new ContractWording(api.Info.Description, new OperationWordings([.. operations.Select(Wording)])),
            new ContractExchanges(DeclaredFields.Of(api), new ContractContents(DeclaredExamples.Of(api, operations, cancellationToken))));
    }

    private static OperationWording Wording(OpenApiOperation operation) =>
        new(operation.OperationId, string.IsNullOrWhiteSpace(operation.Summary) ? operation.Description : operation.Summary);
}
