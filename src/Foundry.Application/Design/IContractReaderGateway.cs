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

    /// <summary>
    /// The contract examples are designed from: the REST one, or the one of an API of events (AsyncAPI 2.x or 3.x). A reader of
    /// REST contracts alone reads that one.
    /// </summary>
    async ValueTask<IExampleContract> ExampleContractAsync(ContractDocument document, CancellationToken cancellationToken) =>
        await ReadAsync(document, cancellationToken);
}
