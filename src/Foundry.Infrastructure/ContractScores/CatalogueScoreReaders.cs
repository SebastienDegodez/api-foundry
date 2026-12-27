using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>Adapter of <see cref="IScoreReaders"/>: what the catalogue tells a person is to an API (<see cref="IApiReaders"/>), as what they read of its score.</summary>
internal sealed class CatalogueScoreReaders(IApiReaders readers) : IScoreReaders
{
    public async Task<ScoreAccess> AccessAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        await readers.OfAsync(api, teams, cancellationToken) switch
        {
            ApiReader.OwnerTeam => ScoreAccess.Criteria,
            ApiReader.Company => ScoreAccess.Totals,
            _ => ScoreAccess.Nothing,
        };

    public Task<IReadOnlyList<ApiName>> ReadableAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        readers.ReadableAsync(teams, cancellationToken);
}
