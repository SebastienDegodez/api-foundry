using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// Adapter of <see cref="IImportedContract"/>: the contract the catalogue publishes as Microcks serves it now
/// (<see cref="IServedContracts"/>), for a few seconds at most, since a person waits for their score.
/// </summary>
internal sealed class CatalogueImportedContract(IServedContracts contracts, TimeProvider clock, TimeSpan patience) : IImportedContract
{
    public async Task<ScorableContract?> OfAsync(ApiName api, CancellationToken cancellationToken)
    {
        var asked = clock.GetUtcNow();
        using var patient = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        patient.CancelAfter(patience);
        try
        {
            return await contracts.OfAsync(api, patient.Token) is { } served ? CatalogueScorableContracts.Scorable(served.Api, served.Text, asked) : null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }
}
