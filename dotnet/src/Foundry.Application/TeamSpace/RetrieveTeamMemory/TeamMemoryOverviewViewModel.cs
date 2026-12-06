using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Read model of the memory zone of the Context screen (E4.2): the values proposed for promotion, the most confirmed first,
/// with their confirmations; the files of <c>.foundry/memory/</c> with their field and their number of values; the
/// confirmations a value needs to be proposed. The Java <c>TeamMemoryOverview</c>.
/// </summary>
public sealed record TeamMemoryOverviewViewModel(
    ValueList<TeamMemoryOverviewViewModel.ProposedValue> Proposed,
    ValueList<TeamMemoryOverviewViewModel.PromotedFile> Promoted,
    int Threshold)
{
    /// <summary>A learned value proposed for promotion.</summary>
    public sealed record ProposedValue(string Field, string Value, int Confirmations);

    /// <summary>A file of <c>.foundry/memory/</c>.</summary>
    public sealed record PromotedFile(string File, string Field, int Values);
}
