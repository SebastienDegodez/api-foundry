using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>Forwarding adapter of <see cref="IArazzoExampleSources"/>: it serves the reads it holds and decides nothing.</summary>
internal sealed class ArazzoExampleSourceReader(
    IOwnedApis rights,
    IGenerationSettings settings,
    IArazzoReaderGateway arazzoReader,
    IWorkflowContractsGateway workflowContracts,
    IContractReaderGateway contractReader) : IArazzoExampleSources
{
    public ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken) =>
        rights.RequireChangeOfAsync(teamSpaceId, contract, cancellationToken);

    public ValueTask<GenerationSettings> SettingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.OfAsync(teamSpaceId, cancellationToken);

    public ValueTask<WrittenWorkflows> ArazzoAsync(ArazzoDocument document, CancellationToken cancellationToken) =>
        arazzoReader.ReadAsync(document, cancellationToken);

    public ValueTask<WorkflowContract> WorkflowContractAsync(ContractDocument contract, CancellationToken cancellationToken) =>
        workflowContracts.ReadAsync(contract, cancellationToken);

    public ValueTask<RestContract> ContractAsync(ContractDocument contract, CancellationToken cancellationToken) =>
        contractReader.ReadAsync(contract, cancellationToken);
}
