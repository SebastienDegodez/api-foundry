using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The one read-only sources port of <c>GenerateArazzoExamplesUseCase</c> (E3.8): the API ownership check, the team
/// space's generation settings, the existing Arazzo document, the workflow contract and the REST contract. Served by one
/// forwarding adapter of Infrastructure that decides nothing.
/// </summary>
public interface IArazzoExampleSources
{
    ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken);

    ValueTask<GenerationSettings> SettingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<WrittenWorkflows> ArazzoAsync(ArazzoDocument document, CancellationToken cancellationToken);

    ValueTask<WorkflowContract> WorkflowContractAsync(ContractDocument contract, CancellationToken cancellationToken);

    ValueTask<RestContract> ContractAsync(ContractDocument contract, CancellationToken cancellationToken);
}
