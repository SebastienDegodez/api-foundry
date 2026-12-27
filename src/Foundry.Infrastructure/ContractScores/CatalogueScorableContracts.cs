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
        await contracts.ContractOfAsync(api, cancellationToken) is { } kept ? Scorable(api, kept.Text, kept.ReadAt) : null;

    /// <summary>This text as a contract to score: named by the same print, whoever read it.</summary>
    internal static ScorableContract Scorable(ApiIdentity api, string text, DateTimeOffset readAt) =>
        new(new ReadText(new ScoredText(api, ContractPrint.Of(text).Digest), readAt), text);
}
