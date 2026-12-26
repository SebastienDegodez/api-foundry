using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ReadPipelineContractQuery"/> (EP-007): for the pipeline of a repository authorised for this API. Everything is read again on
/// every call, so that a revocation counts at the next one: the journal, by the identifier of the repository; on the forge, whether the name the token
/// carries is still, or was, that of this repository, held by the same account, and the run one of its default branch; then whether the team space that
/// authorised it still owns the API and has the repository, by the name the forge gives it now. Whatever is missing, the answer is
/// <see cref="PipelineNotTrustedException"/>; a run of a repository nobody authorised, or that no branch would make safe, is refused before anything
/// else is asked.
/// </summary>
public sealed class ReadPipelineContractUseCase(ITrustedPipelinesGateway journal, IPipelineSources sources, IPipelineContracts contracts)
{
    public async Task<PipelineContract> HandleAsync(ReadPipelineContractQuery query, CancellationToken cancellationToken)
    {
        var (api, run) = query;
        return (await journal.ReadAsync(cancellationToken)).AuthorisedFor(api, run) is { Origin.Grant: { } grant } pipeline
            && await RunningAsync(run, grant, cancellationToken) is { } now
            && await UpholdsAsync(pipeline with { Access = new PipelineAccess(api, now) }, grant, cancellationToken)
            ? await contracts.InForceAsync(api, grant.Space, cancellationToken)
            : throw new PipelineNotTrustedException(api);
    }

    /// <summary>The name of the repository of this run now; none when it is not the one authorised, or the run is not one of its default branch.</summary>
    private async Task<RepositoryName?> RunningAsync(WorkflowRun run, PipelineGrant grant, CancellationToken cancellationToken) =>
        run.Repository.Named() is { } name && await sources.FindAsync(name, cancellationToken) is { } now && now.Runs(run, grant) ? now.Name : null;

    private async Task<bool> UpholdsAsync(TrustedPipeline named, PipelineGrant grant, CancellationToken cancellationToken) =>
        (await PipelineReadings.HoldingsOfAsync(sources, [named], cancellationToken)).Uphold(named.Access, grant);
}
