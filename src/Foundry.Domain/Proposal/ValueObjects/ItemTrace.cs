using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Where a review item's content comes from: its values with their origins and the notes on them (E1.8), and what it
/// is traced from: the scenario it comes from (E1.3), the observed calls it stands for (E2.16).
/// </summary>
public sealed record ItemTrace(ItemValues Traced, TraceSource Source)
{
    internal ItemTrace Corrected(Correction correction)
    {
        return new ItemTrace(Traced.Corrected(correction), Source);
    }

    internal ScenarioProvenance? Scenario()
    {
        return Source.Scenario;
    }

    internal RepresentedCalls? Calls()
    {
        return Source.Calls;
    }

    internal ValueList<ValueProvenance> Values()
    {
        return Traced.Values;
    }

    internal ValueList<ItemNote> Notes()
    {
        return Traced.Notes;
    }
}
