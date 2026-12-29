using Foundry.Application.Catalogue;
using Foundry.Application.ContractScores;

namespace Foundry.Api.Catalogue;

/// <summary>
/// What a search of the catalogue found, as JSON (FR-106, Q2): <c>results</c>, each with its <c>kind</c> (<c>api</c>,
/// <c>operation</c>, <c>field</c> or <c>skill</c>, what the agent of the API can do), its API (<c>api</c>, <c>version</c>, <c>owner</c>), and its <c>operation</c>,
/// <c>field</c> and <c>skill</c> (<c>null</c> when it has none), and the contract / traffic <c>divergences</c> of its API (<c>breaking</c>,
/// <c>nonBreaking</c>, <c>accepted</c>, <c>checkedAt</c>; <c>null</c> when no traffic was observed), its <c>protocol</c> and its import date <c>importedAt</c> (<c>null</c> when unknown),
/// and the status of its contract, its <c>score</c>, for the agents and for the humans, with what Foundry and Microcks add (<c>null</c> for an API without points), 50 at most; <c>total</c>,
/// how many it found in all. The tool search_apis of API Foundry MCP answers the agent this document as it is (EP-002-S03).
/// The term searched is not written back: a term no name holds and a term only a team keeps answer the same bytes (NFR-02).
/// </summary>
internal sealed record CatalogueSearchView(IReadOnlyList<CatalogueSearchResultView> Results, int Total)
{
    public static CatalogueSearchView Of(CatalogueSearchViewModel found, ContractScoresViewModel scored)
    {
        var scores = scored.Scores.ToDictionary(score => score.Api, score => new CatalogueSearchScoreView(score.Agents, score.Humans, score.Contribution), StringComparer.Ordinal);
        return new([.. found.Results.Select(result => new CatalogueSearchResultView(
            KindOf(result.Kind), result.Api.Name.Value, result.Api.Version.Value, CatalogueOwnerView.Of(result.Owner), result.Operation, result.Field, result.Skill,
            result.Divergences is { } divergences
                ? new CatalogueSearchDivergencesView(divergences.Breaking, divergences.NonBreaking, divergences.Accepted, divergences.CheckedAt)
                : null,
            result.Protocol, result.ImportedAt, scores.GetValueOrDefault(result.Api.Name.Value)))],
            found.Total);
    }

    internal static string KindOf(CatalogueSearchResultKind kind) => kind switch
    {
        CatalogueSearchResultKind.Operation => "operation",
        CatalogueSearchResultKind.Field => "field",
        CatalogueSearchResultKind.Skill => "skill",
        _ => "api",
    };
}

/// <summary>A result of a search of the catalogue as JSON.</summary>
internal sealed record CatalogueSearchResultView(
    string Kind, string Api, string Version, CatalogueOwnerView Owner, string? Operation, string? Field, string? Skill, CatalogueSearchDivergencesView? Divergences,
    string Protocol, DateTimeOffset? ImportedAt, CatalogueSearchScoreView? Score);

/// <summary>The status of the contract of the API of a result as JSON, for the agents and for the humans, never its points; and what Foundry and Microcks add beside it, none while no pass counted it.</summary>
internal sealed record CatalogueSearchScoreView(AudienceStatusViewModel Agents, AudienceStatusViewModel Humans, PointsViewModel? Contribution);

/// <summary>The contract / traffic divergences of the API of a result as JSON, a dated fact.</summary>
internal sealed record CatalogueSearchDivergencesView(int Breaking, int NonBreaking, int Accepted, DateTimeOffset CheckedAt);
