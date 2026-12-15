using Foundry.Application.Design.Published;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Port: reads a contract document as a REST contract; refuses any contract but OpenAPI 3.x with
/// <see cref="ContractNotSupportedException"/> (E1.11).
/// </summary>
public interface IContractReaderGateway
{
    /// <summary>The contract the document holds.</summary>
    ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken);
}
