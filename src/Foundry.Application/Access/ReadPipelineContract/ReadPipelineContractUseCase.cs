using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ReadPipelineContractQuery"/> (EP-007): for the pipeline of a repository authorised for this API. Everything is read again on
/// every call, so that a revocation counts at the next one: the journal, by the identifier of the repository; whether the team space that authorised it
/// still owns the API and still has the repository; then, on the forge, whether the name the token carries is still that of this repository, held by the
/// same account, and the run one of its default branch. Whatever is missing, the answer is <see cref="PipelineNotTrustedException"/>; a run of a
/// repository nobody authorised is refused before anything else is asked.
/// </summary>
public sealed class ReadPipelineContractUseCase(ITrustedPipelinesGateway journal, IPipelineSources sources, IPipelineContracts contracts)
{
    public async Task<PipelineContract> HandleAsync(ReadPipelineContractQuery query, CancellationToken cancellationToken)
    {
        var (api, run) = query;
        return (await journal.ReadAsync(cancellationToken)).AuthorisedFor(api, run) is { Origin.Grant: { } grant } pipeline
            && (await PipelineReadings.HoldingsOfAsync(sources, [pipeline], cancellationToken)).Uphold(pipeline.Access, grant)
            && await RunsAsync(run, grant, cancellationToken)
            ? await contracts.InForceAsync(api, grant.Space, cancellationToken)
            : throw new PipelineNotTrustedException(api);
    }

    private async Task<bool> RunsAsync(WorkflowRun run, PipelineGrant grant, CancellationToken cancellationToken) =>
        run.Repository.Named() is { } name && await sources.FindAsync(name, cancellationToken) is { } now && now.Runs(run, grant);
}
