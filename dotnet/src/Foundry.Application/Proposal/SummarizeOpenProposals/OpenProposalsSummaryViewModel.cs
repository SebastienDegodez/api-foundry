namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of <see cref="SummarizeOpenProposalsQuery"/>: how many proposals are not approved yet, how many of their
/// items await a decision, how many values those items trace (E1.8) and how many of them an AI set (E4.4; PRD §19, Vue
/// d'ensemble, zone 5). Port of OpenProposalsSummary.java.
/// </summary>
public sealed record OpenProposalsSummaryViewModel(int OpenProposals, int PendingItems, int Values, int AiValues);
