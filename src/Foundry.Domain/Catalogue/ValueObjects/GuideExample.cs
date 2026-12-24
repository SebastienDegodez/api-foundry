namespace Foundry.Domain.Catalogue;

/// <summary>
/// The verified example the calls of a migration guide hold the values of (FR-304): its name, and whether the traffic gave
/// it, which no partner may read (FR-607); unknown for a guide accepted before it was kept.
/// </summary>
public sealed record GuideExample(string Name, bool? FromTraffic)
{
    /// <summary>
    /// Whether its values may be those of the traffic: as it was accepted, else as the examples delivered of its operation
    /// say, and so when they no longer hold it.
    /// </summary>
    internal bool MayHoldTraffic(IEnumerable<DeliveredApiExample> delivered) =>
        FromTraffic ?? delivered.FirstOrDefault(example => example.Example.Name == Name)?.Observed() ?? true;
}
