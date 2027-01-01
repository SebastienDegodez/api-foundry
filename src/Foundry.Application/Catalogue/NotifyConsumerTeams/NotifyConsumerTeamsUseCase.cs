using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="NotifyConsumerTeamsCommand"/> (FR-303, NFR-02), a step of its own in the pass of the projection, after
/// the catalogue and the operations: for each comparison the last pass kept whose pull request is still open, the operations
/// it breaks (Q2), the services seen calling them in the traffic kept for the version in force, and the team spaces that
/// declare those services (Q1); the notice of each team space is kept in it (Q3), unless the last one of the same proposal
/// names the same operations (Q4). Before the first pass of the catalogue, it writes nothing;
/// it writes nothing either about an API no team owns, whose operations nobody reads (A4.2),
/// nor to a team space from which one of the services compared is hidden: a notice tells no more than the page (A5.2, NFR-A02).
/// </summary>
public sealed class NotifyConsumerTeamsUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IConsumerTeamsGateway teams, IConsumerNoticesGateway notices)
{
    public async Task HandleAsync(NotifyConsumerTeamsCommand command, CancellationToken cancellationToken)
    {
        if ((await catalogue.ReadAsync(cancellationToken))?.WithoutDetailOfTheUnowned() is not { } kept)
        {
            return;
        }

        var privates = await catalogue.PrivateApisAsync(cancellationToken);
        var declared = await teams.DeclaredAsync(cancellationToken);
        var subscribed = await teams.SubscribedAsync(cancellationToken);
        foreach (var comparison in kept.Comparisons)
        {
            var consumers = await InForceConsumers.OfAsync(operations, kept.Entries.Named(comparison.Api()), cancellationToken);
            foreach (var (team, notice) in ConsumerNoticing.NoticesOf(comparison, consumers, declared, subscribed).Where(noticed => kept.Shows(comparison, noticed.Team, privates)))
            {
                await NotifyAsync(team, notice, cancellationToken);
            }
        }
    }

    /// <summary>Keeps the notice in the team space, unless it tells nothing new there (Q4).</summary>
    private async Task NotifyAsync(TeamSpaceId team, ConsumerNotice notice, CancellationToken cancellationToken)
    {
        if ((await notices.NoticesOfAsync(team, cancellationToken)).HasNoticed(notice))
        {
            return;
        }

        await notices.AddAsync(team, notice, cancellationToken);
    }
}
