using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The places a finding points to, in contract order: at least one (E1.9).</summary>
public sealed record Locations
{
    /// <summary>The reason given when a finding points to no place.</summary>
    public const string NeedsOnePlace = "finding-needs-a-place";

    public Locations(IEnumerable<Location> values)
    {
        Values = new ValueList<Location>(values);
        _ = Values.Count > 0 ? 0 : throw new ArgumentException(NeedsOnePlace, nameof(values));
    }

    public ValueList<Location> Values { get; }

    public static Locations Of(Location location) => new([location]);
}
