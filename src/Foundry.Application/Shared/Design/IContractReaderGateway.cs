using Foundry.Domain.Design;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Port: reads a contract document as a REST contract; refuses any contract but OpenAPI 3.x with
/// <see cref="ContractNotSupportedException"/> (E1.11).
/// </summary>
public interface IContractReaderGateway
{
    RestContract Read(ContractDocument document);

    /// <summary>The async twin of <see cref="Read"/>: the same contract, read without blocking.</summary>
    ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken);
}
