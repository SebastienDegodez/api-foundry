using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of the values a team space's traffic proposes to its dictionaries (E4.7): the most observed first, and the
/// number of exchanges a value must be observed in to be proposed. The Java <c>DictionaryProposalList</c>.
/// </summary>
public sealed record DictionaryProposalListViewModel(ValueList<DictionaryProposalListViewModel.ProposedTrafficValue> Proposed, int Threshold)
{
    /// <summary>A value observed in traffic: its field, its value, the exchanges it was observed in and the dictionary it is proposed to.</summary>
    public sealed record ProposedTrafficValue(string Field, string Value, int Observations, string Dictionary);
}
