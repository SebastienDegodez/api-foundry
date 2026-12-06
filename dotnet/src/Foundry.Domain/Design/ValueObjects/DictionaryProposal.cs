namespace Foundry.Domain.Design;

/// <summary>
/// A value observed in traffic proposed to a dictionary of the team (E4.7): the value with its count, and the
/// dictionary's file name.
/// </summary>
public sealed record DictionaryProposal(ObservedValueCount Count, string Dictionary)
{
    public TrafficValue Value => Count.Value;

    public int Observations => Count.Observations;
}
