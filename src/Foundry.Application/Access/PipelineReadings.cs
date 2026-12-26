using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>What the use cases of the trusted pipelines read of the team spaces that authorised them (EP-007). Takes its port as an argument.</summary>
internal static class PipelineReadings
{
    /// <summary>What the team spaces that authorised these pipelines have now, each read once.</summary>
    internal static async Task<PipelineHoldings> HoldingsOfAsync(IPipelineSources sources, IReadOnlyCollection<TrustedPipeline> pipelines, CancellationToken cancellationToken)
    {
        var apis = new Dictionary<TeamSpaceId, IReadOnlyList<ApiName>>();
        foreach (var space in pipelines.Select(pipeline => pipeline.Origin.Grant?.Space).OfType<TeamSpaceId>().Distinct())
        {
            apis[space] = await sources.OwnedByAsync(space, cancellationToken);
        }

        return new PipelineHoldings(apis, await sources.OwnersOfAsync([.. pipelines.Select(pipeline => pipeline.Access.Repository).Distinct()], cancellationToken));
    }

    /// <summary>These pipelines as a page shows them, each with whether its team space still upholds it.</summary>
    internal static async Task<TrustedPipelinesViewModel> ViewAsync(TrustedPipelines held, IPipelineSources sources, bool manageable, CancellationToken cancellationToken) =>
        TrustedPipelinesViewModel.Of(held, await HoldingsOfAsync(sources, held.InForce(), cancellationToken), manageable);
}
