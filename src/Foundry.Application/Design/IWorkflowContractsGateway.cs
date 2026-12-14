using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « What does this contract offer an Arazzo workflow? » (E3.2, E3.4): per operation its <c>operationId</c>,
/// parameters, first success status, the enumerated properties, <c>links</c> and named examples of that success. Refuses
/// any contract but OpenAPI 3.x with <see cref="Shared.Design.ContractNotSupportedException"/>.
/// </summary>
public interface IWorkflowContractsGateway
{
    WorkflowContract Read(ContractDocument contract);

    /// <summary>The async twin of <see cref="Read"/>: the same workflow contract, produced without blocking.</summary>
    ValueTask<WorkflowContract> ReadAsync(ContractDocument contract, CancellationToken cancellationToken);
}
