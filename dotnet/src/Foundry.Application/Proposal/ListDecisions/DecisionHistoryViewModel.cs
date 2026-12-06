using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Read model of the decision journal: its entries, most recent first (E1.13).</summary>
public sealed record DecisionHistoryViewModel(ValueList<DecisionEntry> Entries);
