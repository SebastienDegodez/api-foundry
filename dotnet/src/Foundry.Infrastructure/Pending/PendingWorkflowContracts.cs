using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the reader of a contract's operations and links (Java's <c>SwaggerWorkflowContracts</c>) until it is
/// ported: a contract without operation, so that the lifecycle coverage of a proposal counts no transition.
/// </summary>
public sealed class PendingWorkflowContracts : IWorkflowContractsGateway
{
    public WorkflowContract Read(ContractDocument contract) =>
        new(new WorkflowSource(contract.Name, contract.Name), new WorkflowOperations([]));
}
