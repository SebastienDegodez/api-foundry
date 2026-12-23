using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Api.Proposals;

/// <summary>
/// Composition root of the retries of the automatic merges (E4.3): the use case that schedules them, run again by
/// <see cref="AutomaticMergeRetries"/> every <c>foundry.automatic-merge.interval</c>
/// (<c>FOUNDRY_AUTOMATIC_MERGE_INTERVAL</c>): a Foundry duration, <c>PT2M</c> by default; zero or negative switches the retries
/// off. A pull request the forge was not ready for merges at most one interval after the forge is.
/// </summary>
internal static class AutomaticMergeComposition
{
    public const string Setting = "foundry.automatic-merge.interval";
    public const string StandardInterval = "PT2M";

    public static IServiceCollection AddFoundryAutomaticMergeRetries(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IAutomaticMergeLog, LoggedAutomaticMerges>();
        // Read here, before the host is built: an interval out of range stops the start before any service runs.
        var interval = ProposalPurgeComposition.IntervalOf(configuration, Setting, StandardInterval);
        services.AddHostedService(provider =>
        {
            // Resolved once, here, when the retries are on: a missing gateway stops the start, not the first round.
            Func<PassId, CancellationToken, Task> round = interval > TimeSpan.Zero
                ? RoundOf(provider.GetRequiredService<MergeAutomaticallyUseCase>())
                : (_, _) => Task.CompletedTask;
            return new AutomaticMergeRetries(round, interval, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<AutomaticMergeRetries>>());
        });
        return services;
    }

    private static Func<PassId, CancellationToken, Task> RoundOf(MergeAutomaticallyUseCase merges) =>
        (pass, stopping) => merges.HandleAsync(new RetryAutomaticMergesCommand(pass), stopping);
}
