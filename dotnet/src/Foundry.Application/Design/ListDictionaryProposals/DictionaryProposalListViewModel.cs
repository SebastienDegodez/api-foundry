using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="ListDictionaryProposalsQuery"/> (E4.7): the values proposed to the team space's dictionaries,
/// the most observed first, and the number of exchanges a value must be observed in to be proposed.
/// </summary>
public sealed record DictionaryProposalListViewModel(ValueList<DictionaryProposalListViewModel.ProposedValue> Proposed, int Threshold)
{
    /// <summary>
    /// A value observed in traffic: its field, its value, the number of exchanges it was observed in and the dictionary it
    /// is proposed to.
    /// </summary>
    public sealed record ProposedValue(string Field, string Value, int Observations, string Dictionary);
}
