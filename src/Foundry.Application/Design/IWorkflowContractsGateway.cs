using Foundry.Application.Design.Published;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « What does this contract offer an Arazzo workflow? » (E3.2, E3.4): per operation its <c>operationId</c>,
/// parameters, first success status, the enumerated properties, <c>links</c> and named examples of that success. Refuses
/// any contract but OpenAPI 3.x with <see cref="ContractNotSupportedException"/>.
/// </summary>
public interface IWorkflowContractsGateway
{
    ValueTask<WorkflowContract> ReadAsync(ContractDocument contract, CancellationToken cancellationToken);
}
