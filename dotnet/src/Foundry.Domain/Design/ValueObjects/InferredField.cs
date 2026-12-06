namespace Foundry.Domain.Design;

/// <summary>
/// A field of a consolidated document as <c>schema.inference v1</c> inferred it (PRD §8): where it was observed and
/// what.
/// </summary>
public sealed record InferredField(SchemaPath At, FieldObservation Observation)
{
    /// <summary>Whether every object that could carry it did; the entries of a map never are, however many there were.</summary>
    public bool Required() => Observation.Presence.Required() && !At.NamesEntries();
}
