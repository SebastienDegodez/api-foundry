namespace Foundry.Domain.Design;

/// <summary>The declared body fields one call carries (FR-103), each once: never a value.</summary>
internal sealed class CarriedFields
{
    private readonly HashSet<BodyFieldPlace> carried = [];

    internal void MarkPresent(BodyFieldPlace field) => carried.Add(field);

    /// <summary>These fields and those of a part of the same call.</summary>
    internal void Keep(CarriedFields other) => carried.UnionWith(other.carried);

    internal IReadOnlySet<BodyFieldPlace> PresentFields() => carried.ToHashSet();
}
