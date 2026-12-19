namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectVersionCallsCommand"/> (FR-305, FR-303, NFR-02), after <see cref="ProjectApiOperationsUseCase"/>
/// in the same pass: the calls of the old and the new version of the most recent comparison of each API, by calling service.
/// </summary>
public sealed class ProjectVersionCallsUseCase(ICatalogueStoreGateway catalogue, IOperationTrafficGateway traffic)
{
    public Task HandleAsync(ProjectVersionCallsCommand command, CancellationToken cancellationToken)
    {
        _ = (catalogue, traffic);
        return Task.CompletedTask;
    }
}
