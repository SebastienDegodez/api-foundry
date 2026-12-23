using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An operation of the contract of an API as its owner team may mask it (FR-602): its names, its fields and its examples.</summary>
public sealed record MaskableOperation(NamedOperation Named, MaskableParts Parts)
{
    /// <summary>Whether it holds this part, named by this operation.</summary>
    internal bool Holds(MaskedPart part) => part.Operation == Named.Key && (part.IsTheOperation || Parts.Hold(part));

    /// <summary>Every way a text names it: its verb and path, its path alone, its <c>operationId</c>.</summary>
    internal IEnumerable<string> OperationNames() => [Named.Key.Value, PathOf(Named.Key), .. Named.Id is { } id ? [id.Text] : (string[])[]];

    /// <summary>The names of its fields these masks hide.</summary>
    internal IEnumerable<string> FieldNamesHiddenBy(PartnerMasks masks) => Parts.Fields.Where(field => masks.Hide(Named, field.Spot)).Select(field => field.Spot.Name());

    /// <summary>The names of its fields these masks leave.</summary>
    internal IEnumerable<string> FieldNamesLeftBy(PartnerMasks masks) => Parts.Fields.Where(field => !masks.Hide(Named, field.Spot)).Select(field => field.Spot.Name());

    private static string PathOf(OperationKey key) => key.Value[(key.Value.IndexOf(' ', StringComparison.Ordinal) + 1)..];
}

/// <summary>The fields of an operation, those of its request then those of its responses, and the names of its examples.</summary>
public sealed record MaskableParts(ValueList<MaskableField> Fields, ValueList<string> Examples)
{
    /// <summary>Whether this field or this example is one of them.</summary>
    internal bool Hold(MaskedPart part) =>
        part is MaskedField { Field: var spot } && Fields.Any(field => field.Spot == spot)
        || part is MaskedExample { Example: var example } && Examples.Contains(example);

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
