using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: what a person may read of the score of an API, as the catalogue tells who sees the API and which team owns it.</summary>
public interface IScoreReaders
{
    /// <summary>What a person of these teams reads of the score of this API.</summary>
    Task<ScoreAccess> AccessAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>The APIs whose score a person of these teams reads, at least its totals.</summary>
    Task<IReadOnlyList<ApiName>> ReadableAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}

/// <summary>
/// What a person reads of a score: nothing for an API they do not see or that no team owns, its totals and those of its
/// families of criteria for the company, its points on each criterion for its owner team.
/// </summary>
public enum ScoreAccess
{
    Nothing,
    Totals,
    Criteria,
}
