namespace Foundry.Application.Catalogue;

/// <summary>Handles <see cref="AnnounceServiceEndCommand"/> (FR-305).</summary>
public sealed class AnnounceServiceEndUseCase(IKeptCatalogueGateway catalogue, IServiceEndJournalGateway journal, TimeProvider clock)
{
    public Task HandleAsync(AnnounceServiceEndCommand command, CancellationToken cancellationToken)
    {
        _ = (catalogue, journal, clock, command, cancellationToken);
        return Task.CompletedTask;
    }
}
