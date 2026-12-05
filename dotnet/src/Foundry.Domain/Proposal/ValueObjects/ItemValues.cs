using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The values of a review item with their origins, and the notes on them, in the order the producer met them (E1.8).
/// </summary>
public sealed record ItemValues(ValueList<ValueProvenance> Values, ValueList<ItemNote> Notes)
{
    public static ItemValues None()
    {
        return new ItemValues([], []);
    }

    internal ItemValues Corrected(Correction correction)
    {
        return new ItemValues(Values.Select(correction.ApplyTo).ToValueList(), Notes);
    }
}
