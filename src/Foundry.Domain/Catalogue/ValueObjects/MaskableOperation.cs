using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An operation of the contract of an API as its owner team may mask it (FR-602): its names, its fields and its examples.</summary>
public sealed record MaskableOperation(NamedOperation Named, MaskableParts Parts)
{
    /// <summary>Whether it holds this part, named by this operation.</summary>
    internal bool Holds(MaskedPart part) => part.Operation == Named.Key && HoldsAlike(part);

    /// <summary>Whether it holds a part like this one, whatever the operation that names it.</summary>
    internal bool HoldsAlike(MaskedPart part) => part.IsTheOperation || Parts.Hold(part);

    /// <summary>The names of its fields these masks hide.</summary>
    internal IEnumerable<string> FieldNamesHiddenBy(PartnerMasks masks) => FieldNames(masks.About(Named), hidden: true);

    /// <summary>The names of its fields these masks leave.</summary>
    internal IEnumerable<string> FieldNamesLeftBy(PartnerMasks masks) => FieldNames(masks.About(Named), hidden: false);

    /// <summary>The names of the fields of its request these masks hide.</summary>
    internal IEnumerable<string> RequestFieldNamesHiddenBy(PartnerMasks masks) =>
        Parts.Fields.Where(field => MaskableField.StatusOf(field.Spot.Place) is null && masks.Hide(Named, field.Spot)).Select(field => field.Spot.Name());

    /// <summary>Whether it has a field at this place.</summary>
    internal bool HoldsField(FieldSpot spot) => Parts.Fields.Any(field => field.Spot == spot);

    /// <summary>The names of its examples these masks leave.</summary>
    internal IEnumerable<string> ExamplesLeftBy(PartnerMasks masks) => Parts.Examples.Where(example => !masks.Hide(Named, example));

    private IEnumerable<string> FieldNames(PartnerMasks about, bool hidden) => Parts.Fields.Where(field => about.Cover(field.Spot) == hidden).Select(field => field.Spot.Name());
}

/// <summary>The fields of an operation, those of its request then those of its responses, and the names of its examples.</summary>
public sealed record MaskableParts(ValueList<MaskableField> Fields, ValueList<string> Examples)
{
    /// <summary>Whether this field or this example is one of them.</summary>
    internal bool Hold(MaskedPart part) =>
        part is MaskedField { Field: var spot } && Fields.Any(field => field.Spot == spot)
        || part is MaskedExample { Example: var example } && Examples.Contains(example);

    /// <summary>Where the field of this part went, in the request or in the responses as before; nowhere while it is still in its place, nor for another part.</summary>
    internal IEnumerable<FieldSpot> NextPlacesOf(MaskedPart part) =>
        part is MaskedField { Field: var spot } && !Hold(part) ? Fields.Select(field => field.Spot).Where(spot.MayHaveMovedTo) : [];

    /// <summary>Whether a request needs this field, so that a partner who does not see it could not call the operation.</summary>
    internal bool Require(MaskedPart part) => part is MaskedField { Field: var spot } && Fields.Any(field => field.Spot == spot && field.RequiredInRequest());
}

/// <summary>A field of an operation, and whether the contract requires it where it sits.</summary>
public sealed record MaskableField(FieldSpot Spot, bool Required)
{
    private const string Response = "response ";

    /// <summary>The place of a field of the response of this status: <c>response 200</c>.</summary>
    public static string PlaceOf(string status) => Response + status;

    /// <summary>The status of the response at this place; none for a place of the request.</summary>
    public static string? StatusOf(string place) => place.StartsWith(Response, StringComparison.Ordinal) ? place[Response.Length..] : null;

    /// <summary>Whether a request that carries what holds it must carry it.</summary>
    public bool RequiredInRequest() => Required && StatusOf(Spot.Place) is null;
}
