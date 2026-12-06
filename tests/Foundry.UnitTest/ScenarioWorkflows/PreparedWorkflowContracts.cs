using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// Double of the <see cref="IWorkflowContractsGateway"/> gateway: answers the contract the Background describes, whatever
/// document is read. The swagger-parser adapter is proven by the infrastructure tests on the reference Order API 1.3. Port
/// of PreparedWorkflowContracts.java.
/// </summary>
internal sealed class PreparedWorkflowContracts(Func<WorkflowContract> contract) : IWorkflowContractsGateway
{
    public WorkflowContract Read(ContractDocument document) => contract();
}
