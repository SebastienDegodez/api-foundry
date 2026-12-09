using Foundry.Application.Proposal;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Api.Proposals;

/// <summary>
/// Composition root of the follow-up of the delivered pull requests (FR-104): the use case over the registered delivered
/// examples journal, the forges' merge gateway and the decision clock, run by <see cref="DeliveredPullRequestsFollowUp"/>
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
        services.TryAddSingleton(provider => new FollowDeliveredPullRequestsUseCase(
            provider.GetRequiredService<IDeliveredExamplesJournalGateway>(), provider.GetRequiredService<IPullRequestMergesGateway>(),
            provider.GetRequiredService<IDecisionClock>(), provider.GetRequiredService<IPullRequestFollowUpLog>()));
        services.AddHostedService(provider =>
        {
            var interval = ProposalPurgeComposition.IntervalOf(configuration, Setting);
            // Resolved once, here, when the follow-up is on: a missing gateway stops the start, not the first round.
            Action round = interval > TimeSpan.Zero
                ? RoundOf(provider.GetRequiredService<FollowDeliveredPullRequestsUseCase>())
                : () => { };
            return new DeliveredPullRequestsFollowUp(round, interval, provider.GetRequiredService<TimeProvider>(),
                provider.GetRequiredService<ILogger<DeliveredPullRequestsFollowUp>>());
        });
        return services;
    }

    private static Action RoundOf(FollowDeliveredPullRequestsUseCase follow) => () => follow.Handle(new FollowDeliveredPullRequestsCommand());
}
