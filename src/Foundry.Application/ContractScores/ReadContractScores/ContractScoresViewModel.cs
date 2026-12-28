using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;

namespace Foundry.Application.ContractScores;

/// <summary>The status of the contract of each API that has one, by name; an API without points is not among them.</summary>
public sealed record ContractScoresViewModel(IReadOnlyList<ApiScoreViewModel> Scores);

/// <summary>
/// What the page « Qualité » of the catalogue shows of an API: the status of its contract for the agents and for the humans, never its points, and
/// what Foundry and Microcks add beside it, as the last pass counted it; none while no pass did.
/// </summary>
public sealed record ApiScoreViewModel(string Api, AudienceStatusViewModel Agents, AudienceStatusViewModel Humans, PointsViewModel? Contribution)
{
    internal static ApiScoreViewModel Of(KeptScore kept, Contribution? added)
    {
        var score = ContractScoreViewModel.Of(kept, detailed: false, []);
        return new(kept.Origin.Text.Api.Name.Value, AudienceStatusViewModel.Of(score.Agents), AudienceStatusViewModel.Of(score.Humans),
            added is null ? null : PointsViewModel.Of(added.Total()));
    }
}

/// <summary>The status for one audience (<c>machine-readable</c>) and the share of the points, out of 100, which compares two contracts whose totals differ; and until when the status is only kept since the grid changed, none otherwise.</summary>
public sealed record AudienceStatusViewModel(int Percent, string Status, DateTimeOffset? KeptUntil)
{
    internal static AudienceStatusViewModel Of(AudienceScoreViewModel score) => new(score.Percent, score.Status, score.Grace?.Until);
}
