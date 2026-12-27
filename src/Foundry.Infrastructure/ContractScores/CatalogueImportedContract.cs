using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// Adapter of <see cref="IImportedContract"/>: the contract the catalogue publishes as Microcks serves it now
/// (<see cref="IServedContracts"/>), for a few seconds at most, since a person waits for their score; what takes longer is told in the log.
/// </summary>
internal sealed class CatalogueImportedContract(IServedContracts contracts, TimeProvider clock, TimeSpan patience, Action<string>? late = null) : IImportedContract
{
    private readonly Action<string> unanswered = late ?? StoreFiles.Warn;

    public async Task<ScorableContract?> OfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var asked = clock.GetUtcNow();
        using var patient = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        patient.CancelAfter(patience);
        try
        {
            return await contracts.OfAsync(api, patient.Token) is { } served && served.Owners.Intersect(teams).Any()
                ? CatalogueScorableContracts.Scorable(served.Api, served.Text, asked)
                : null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            unanswered($"The contract imported last was not read within {patience.TotalSeconds:0} seconds: the last score is shown");
            return null;
        }
    }
}
