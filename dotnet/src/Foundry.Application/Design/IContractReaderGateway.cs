using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Port: reads a contract document as a REST contract; refuses any contract but OpenAPI 3.x with
/// <see cref="Shared.Design.ContractNotSupportedException"/> (E1.11).
/// </summary>
public interface IContractReaderGateway
{
    RestContract Read(ContractDocument document);
}
