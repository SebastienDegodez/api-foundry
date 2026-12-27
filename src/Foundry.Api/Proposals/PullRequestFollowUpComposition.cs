using Foundry.Domain.SharedKernel;
using Foundry.Application.Proposal;
using Foundry.Infrastructure.Proposals;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Api.Proposals;

/// <summary>
/// Composition root of the follow-up of the opened pull requests (FR-104): the use case over the registered delivered
/// examples journal, the forges' merge gateway and the decision clock, run by <see cref="OpenedPullRequestsFollowUp"/>
/// every <c>foundry.proposals.follow-up-interval</c> (<c>FOUNDRY_PROPOSALS_FOLLOW_UP_INTERVAL</c>): ISO-8601 (<c>PT10M</c>,
/// the default) or <c>hh:mm:ss</c>; zero or negative, as <c>PT0S</c>, switches the follow-up off. A merge or a closing shows
/// in the team space at most one interval after the forge made it.
/// </summary>
internal static class PullRequestFollowUpComposition
{
    public const string Setting = "foundry.proposals.follow-up-interval";

    public static IServiceCollection AddFoundryPullRequestFollowUp(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IPullRequestFollowUpLog, LoggedPullRequestFollowUp>();
        services.TryAddSingleton(provider => new FollowOpenedPullRequestsUseCase(
            ProposalModule.FollowedDeliveriesOf(provider), provider.GetRequiredService<IPullRequestMergesGateway>(),
            provider.GetRequiredService<IDecisionClock>(), provider.GetRequiredService<IPullRequestFollowUpLog>()));
        // Read here, before the host is built: an interval out of range stops the start before any service runs.
        var interval = ProposalPurgeComposition.IntervalOf(configuration, Setting);
        services.AddHostedService(provider =>
        {
            // Resolved once, here, when the follow-up is on: a missing gateway stops the start, not the first round.
            Func<PassId, CancellationToken, Task> round = interval > TimeSpan.Zero
                ? RoundOf(provider.GetRequiredService<FollowOpenedPullRequestsUseCase>())
                : (_, _) => Task.CompletedTask;
            return new OpenedPullRequestsFollowUp(round, interval, provider.GetRequiredService<TimeProvider>(),
                provider.GetRequiredService<ILogger<OpenedPullRequestsFollowUp>>());
        });
        return services;
    }

    private static Func<PassId, CancellationToken, Task> RoundOf(FollowOpenedPullRequestsUseCase follow) =>
        (pass, stopping) => follow.HandleAsync(new FollowOpenedPullRequestsCommand(pass), stopping);
}
