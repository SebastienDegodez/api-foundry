using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>Reads a contract by its sort: an OpenAPI document (<see cref="OpenApiContractReadings"/>), else an AsyncAPI one (<see cref="AsyncApiContractReadings"/>).</summary>
internal sealed class ContractReadings(OpenApiContractReadings calls) : IContractReadingsGateway
{
    public ContractToScore? Read(string content, CancellationToken cancellationToken) =>
        calls.Read(content, cancellationToken) ?? AsyncApiContractReadings.Read(content, cancellationToken);

    public ContractFlaw Flaw(string content) => AsyncApiContractReadings.Flaw(content) ?? calls.Flaw(content) switch
    {
        { Reason: ContractNotReadableReason.NotOpenApi } => new ContractFlaw(ContractNotReadableReason.NeitherOpenApiNorAsyncApi, null),
        var flaw => flaw,
    };
}
