using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.Contract;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>Adapter of <see cref="IScorableContracts"/>: the contracts the catalogue publishes (<see cref="IKeptContracts"/>), each named by the print of its text.</summary>
internal sealed class CatalogueScorableContracts(IKeptContracts contracts) : IScorableContracts
{
    public Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken) => contracts.ApisAsync(cancellationToken);

    public async Task<ScorableContract?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await contracts.TextOfAsync(api, cancellationToken) is { } text
            ? new ScorableContract(new ScoredText(api, ContractPrint.Of(text).Digest), text)
            : null;
}
