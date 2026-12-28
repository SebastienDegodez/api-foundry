using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>
/// The points of a contract that is not imported: for the agents and for the humans, those of each criterion included, and how to
/// earn more, what brings the most first, and what is too heavy for an agent. It has no date nor move: nothing of it is kept.
/// </summary>
public sealed record ContractAppraisalViewModel(AudienceScoreViewModel Agents, AudienceScoreViewModel Humans, IReadOnlyList<ImprovementViewModel> Improvements, IReadOnlyList<OverloadViewModel> Overloads)
{
    internal static ContractAppraisalViewModel Of(ContractAppraisal appraisal) => new(
        AudienceScoreViewModel.OfAgents(appraisal.Score, detailed: true),
        AudienceScoreViewModel.OfHumans(appraisal.Score, detailed: true),
        [.. appraisal.Advice.Improvements.Select(ImprovementViewModel.Of)],
        OverloadViewModel.Of(appraisal));
}
