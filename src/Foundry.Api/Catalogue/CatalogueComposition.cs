using Foundry.Domain.SharedKernel;
using Foundry.Api.Proposals;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractScores;

namespace Foundry.Api.Catalogue;

/// <summary>
/// Composition root of the catalogue of the portal (FR-101, FR-102): its store and use cases, and its projection, run by
/// <see cref="CatalogueProjection"/> at start then every <c>foundry.catalogue.projection-interval</c>
/// (<c>FOUNDRY_CATALOGUE_PROJECTION_INTERVAL</c>): ISO-8601 (<c>PT10M</c>, the default) or <c>hh:mm:ss</c>; zero or
/// negative, as <c>PT0S</c>, switches the projection off. Each pass runs under the projection lock: one replica at a time.
/// The pass first reads in Microcks the delivered examples of every team space (FR-104, EP-001-S12), so that the examples the
/// catalogue keeps carry the last tests of the same pass (EP-001-S13); then, even when Microcks failed, the catalogue, its
/// examples and the operations of each API it listed (FR-103); then it sums the traffic counts of every replica (FR-102,
/// FR-103), even when the catalogue failed: each step runs whatever the steps before it did, and every failure of the pass is
/// thrown at its end, together; last, the scorings of the contracts that changed are planned and done and the SDK repositories follow the contracts in force (EP-007). The views of the partner companies are written by a pass of their own, every
/// <c>foundry.catalogue.partner-projection-interval</c> (<c>PT1M</c> by default, at most <c>PT5M</c>, Q4), and their mocks after them (FR-604).
/// </summary>
internal static class CatalogueComposition
{
    public const string Setting = CatalogueModule.ProjectionInterval;

    /// <summary>How long a scoring that is due waits at most: a person who asks for it reads it within a minute.</summary>
    private static readonly TimeSpan ScoringInterval = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddFoundryCatalogueProjection(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCatalogueModule(configuration);
        services.AddClientGenerationModule(configuration);
        services.AddContractScoresModule(configuration);
        services.AddSingleton<AgentContribution>();
        services.AddHostedService(provider =>
        {
            var interval = ProposalPurgeComposition.IntervalOf(configuration, Setting);
            // Resolved once, here, when the projection is on: a missing service stops the start, not the first pass.
            Func<PassId, CancellationToken, Task> pass = interval > TimeSpan.Zero
                ? CatalogueModule.ProjectionPassOf(provider, ContractScoresModule.FollowingPassOf(provider), ContractScoresModule.ContributionPassOf(provider), ClientGenerationModule.FollowingPassOf(provider))
                : (_, _) => Task.CompletedTask;
            return new CatalogueProjection(pass, interval, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<CatalogueProjection>>());
        });
        // #1014: between two passes of the catalogue, the scorings that failed are tried again, and those a team asked for are done.
        services.AddSingleton<IHostedService>(provider =>
        {
            var on = ProposalPurgeComposition.IntervalOf(configuration, Setting) > TimeSpan.Zero;
            return new CatalogueProjection(
                on ? ContractScoresModule.ScoringPassOf(provider) : (_, _) => Task.CompletedTask,
                on ? ScoringInterval : TimeSpan.Zero, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<CatalogueProjection>>());
        });
        // EP-006-S01 (FR-601, Q4): the views of the partner companies, and the « public » one (FR-602), written again at most five minutes apart from what the
        // last pass of the catalogue kept and the journal of the openings; an interval beyond five minutes stops the start.
        // Added as such: AddHostedService would drop a second CatalogueProjection (TryAddEnumerable on its type).
        var partners = CatalogueModule.PartnerProjectionIntervalOf(configuration);
        services.AddSingleton<IHostedService>(provider => new CatalogueProjection(
            partners > TimeSpan.Zero ? CatalogueModule.PartnerPassOf(provider) : (_, _) => Task.CompletedTask,
            partners, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<CatalogueProjection>>()));
        return services;
    }
}
