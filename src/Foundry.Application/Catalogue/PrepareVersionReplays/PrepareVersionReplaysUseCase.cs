namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="PrepareVersionReplaysCommand"/> (FR-302, NFR-03), after <see cref="ProjectApiExamplesUseCase"/> in the
/// same pass: opens the replay pull request of each version a pull request proposes, with the verified examples of the
/// version in force. Not built yet.
/// </summary>
public sealed class PrepareVersionReplaysUseCase(ICatalogueStoreGateway catalogue, IReplayExamplesGateway microcks, IReplayPullRequestsGateway forge, TimeProvider clock)
{
    public Task HandleAsync(PrepareVersionReplaysCommand command, CancellationToken cancellationToken)
    {
        _ = (catalogue, microcks, forge, clock, command, cancellationToken);
        return Task.CompletedTask;
    }
}
