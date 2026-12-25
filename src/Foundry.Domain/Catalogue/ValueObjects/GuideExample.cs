using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The verified example the calls of a migration guide hold the values of (FR-304): its name, and where these values come
/// from, as the review that accepted the guide found them.
/// </summary>
public sealed record GuideExample(string Name, GuideValues Values)
{
    /// <summary>The example of a guide accepted before Foundry kept the origins of its values: no agent reads them.</summary>
    public GuideExample(string name, bool? fromTraffic)
        : this(name, new GuideValues(fromTraffic, []))
    {
    }

    /// <summary>Whether its values may be those of the traffic: so they may when it is not known.</summary>
    internal bool MayHoldTraffic() => Values.FromTraffic ?? true;
}

/// <summary>
/// Where the values of the example of a guide come from: whether the traffic gave them, which no partner may read (FR-607),
/// unknown for a guide accepted before it was kept; and their kinds of origin (<c>contract</c>), never a value, none when Foundry
/// could not establish them.
/// </summary>
public sealed record GuideValues(bool? FromTraffic, ValueList<string> Origins)
{
    /// <summary>
    /// Whether an agent may read every one of them (NFR-02), decided when it reads by the rule of the examples
    /// (<see cref="ExampleMaking.IsReadableByAgents"/>): a rule made stricter also closes the guides accepted before.
    /// </summary>
    public bool AreReadableByAgents() => ExampleMaking.AreReadableByAgents(FromTraffic ?? true, Origins);
}
