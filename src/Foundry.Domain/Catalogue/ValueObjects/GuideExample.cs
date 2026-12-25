namespace Foundry.Domain.Catalogue;

/// <summary>
/// The verified example the calls of a migration guide hold the values of (FR-304): its name, and who may read these values,
/// as the review that accepted the guide found them.
/// </summary>
public sealed record GuideExample(string Name, GuideValues Values)
{
    /// <summary>The example of a guide accepted before Foundry kept whether an agent may read its values: it may not.</summary>
    public GuideExample(string name, bool? fromTraffic)
        : this(name, new GuideValues(fromTraffic, false))
    {
    }

    /// <summary>Whether its values may be those of the traffic: so they may when it is not known.</summary>
    internal bool MayHoldTraffic() => Values.FromTraffic ?? true;
}

/// <summary>
/// Who may read the values of the example of a guide: whether the traffic gave them, which no partner may read (FR-607),
/// unknown for a guide accepted before it was kept; and whether an agent may read every one of them
/// (<see cref="ExampleMaking.IsReadableByAgents"/>, NFR-02).
/// </summary>
public sealed record GuideValues(bool? FromTraffic, bool ReadableByAgents);
