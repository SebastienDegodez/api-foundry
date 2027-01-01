using Foundry.Application.Design;

namespace Foundry.Infrastructure.Design;

/// <summary>Test design's <see cref="ITrafficCandidateSources"/>: the two ports it is made of.</summary>
internal sealed record TrafficCandidateSources(ITrafficDesignSources Rest, IGraphQlTrafficSources GraphQl) : ITrafficCandidateSources;
