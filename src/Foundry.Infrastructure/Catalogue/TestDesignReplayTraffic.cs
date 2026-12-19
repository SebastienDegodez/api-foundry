using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IReplayTraffic"/> (FR-302, Q2, Q3): asks Test design's published
/// <see cref="IDesignOperationTraffic"/> for the calls every replica counted of the version in force, and
/// <see cref="IDesignTrafficSamples"/> for the samples of the traffic the owner team received, both over the window that
/// ends at the pass, its duration that of the staleness threshold of the instance; an API of no team has no traffic of
/// its own, hence no sample. A Microcks or a repository that does not answer the read of the contract is the
/// catalogue's own refusal: the next pass tries again. The composition of the two contexts lives here, never in a use
/// case.
/// </summary>
internal sealed class TestDesignReplayTraffic(IDesignTrafficSamples samples, IDesignOperationTraffic counts, StalenessThreshold threshold) : IReplayTraffic
{
    public async ValueTask<ReplayTraffic> ObservedAsync(ApiIdentity inForce, ApiOwner owner, DateTimeOffset pass, CancellationToken cancellationToken)
    {
        var since = threshold.StartOfWindowEndingAt(pass);
        var counted = (await counts.CountSinceAsync(since, cancellationToken).ConfigureAwait(false))
            .Where(api => api.Api == inForce)
            .SelectMany(api => api.Operations)
            .Select(operation => new OperationCalls(operation.Operation, operation.Calls))
            .ToList();
        if (owner.Teams.Count == 0)
        {
            return new ReplayTraffic(counted, []);
        }

        try
        {
            // The first team of the owner by name: ApiOwner keeps its teams distinct, in ordinal order, so an API of several
            // teams is always sampled from the same team space.
            var sampled = await samples.SampledSinceAsync(owner.Teams[0], inForce, since, cancellationToken).ConfigureAwait(false);
            return new ReplayTraffic(counted, [.. sampled.Select(Sample)]);
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
        catch (RepositoryUnavailableException unavailable)
        {
            throw new CatalogueRepositoryUnavailableException(unavailable);
        }
    }

    private static TrafficSample Sample(PublishedTrafficSample sample) => new(
        new ReplayableExample(
            sample.Operation,
            sample.Name,
            new ReplayedRequest(sample.Request.Parameters, sample.Request.Headers, sample.Request.Body),
            new ReplayedResponse(sample.Response.Status, sample.Response.MediaType, [], sample.Response.Body)),
        sample.Calls,
        sample.Algorithm);
}
