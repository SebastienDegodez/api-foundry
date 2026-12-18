using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="NotifyConsumerTeamsCommand"/> (FR-303, NFR-02), a step of its own in the pass of the projection, after
/// the catalogue and the operations: for each comparison the last pass kept whose pull request is still open, the operations
/// it breaks (Q2), the services seen calling them in the traffic kept for the version in force, and the team spaces that
/// declare those services (Q1); the notice of each team space is kept in it (Q3), unless the last one of the same proposal
/// names the same operations (Q4). Before the first pass of the catalogue, it writes nothing.
/// </summary>
public sealed class NotifyConsumerTeamsUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IConsumerTeamsGateway teams, IConsumerNoticesGateway notices)
{
    public async Task HandleAsync(NotifyConsumerTeamsCommand command, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept)
        {
            return;
        }

        var declared = await teams.DeclaredAsync(cancellationToken);
        foreach (var comparison in kept.Comparisons)
        {
            var consumers = await ConsumersAsync(kept.Entries.Named(comparison.Api()), cancellationToken);
            foreach (var (team, notice) in ConsumerNoticing.NoticesOf(comparison, consumers, declared))
            {
                await NotifyAsync(team, notice, cancellationToken);
            }
        }
    }

    /// <summary>The services seen calling each operation of the version in force of the API; none without traffic kept for it.</summary>
    private async Task<OperationConsumers> ConsumersAsync(CatalogueEntry? inForce, CancellationToken cancellationToken) =>
        inForce is not null && await operations.TrafficOfAsync(inForce.Api.Identity, cancellationToken) is { } traffic
            ? traffic.Consumers()
            : OperationConsumers.None;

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
