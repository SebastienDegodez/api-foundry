namespace Foundry.Domain.ClientGeneration;

/// <summary>One change between two versions of a contract, as the portal classified it (FR-301, FR-505).</summary>
public sealed record ClassifiedChange(ChangedPlace Place, ClassifiedFact What)
{
    private const string Property = "property";
    private const string Required = "required";
    private const string Added = "added";

    /// <summary>Whether it breaks a client generated with these filters: classified breaking, on an operation the client holds.</summary>
    public bool Breaks(GenerationFilters filters)
    {
        ArgumentNullException.ThrowIfNull(filters);
        return What.Ruling.IsBreaking() && filters.Keep(Place.Operation.Address);
    }

    /// <summary>
    /// Whether it makes the consumer send a field they could leave out: a field of the request that becomes required, or a new
    /// one that is, which alone makes a field added to a request breaking.
    /// </summary>
    public bool RequiresAField() =>
        Place.Part.IsInRequest() && What.Ruling is { Sign: Added } && What.Ruling.IsBreaking() && What.Fact.Kind is Required or Property;
}
