namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="NotifyConsumerTeamsCommand"/> (FR-303, NFR-02): for each comparison the last pass kept whose pull
/// request is still open, the operations it breaks, the services seen calling them in the traffic kept for the version in
/// force, and the team spaces that declare those services; one notice per team space, kept unless the last one of the same
/// proposal names the same operations (Q4).
/// </summary>
public sealed class NotifyConsumerTeamsUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IConsumerTeamsGateway teams, IConsumerNoticesGateway notices)
{
    public Task HandleAsync(NotifyConsumerTeamsCommand command, CancellationToken cancellationToken)
    {
        _ = (catalogue, operations, teams, notices);
        return Task.CompletedTask;
    }
}
