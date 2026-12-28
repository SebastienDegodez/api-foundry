using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The masks of one API in force (FR-602), first-class collection, in the order they were put: what no partner sees of it. A
/// mask about an operation, a field or an example that no longer exists hides nothing and stays, until it is lifted.
/// </summary>
public sealed class PartnerMasks : IEnumerable<PartnerMask>
{
    private readonly IReadOnlyList<PartnerMask> masks;

    private PartnerMasks(IEnumerable<PartnerMask> masks)
    {
        this.masks = [.. masks];
    }

    /// <summary>Nothing hidden.</summary>
    public static PartnerMasks None { get; } = new([]);

    public static PartnerMasks Of(IEnumerable<PartnerMask> masks) => new(masks);

    /// <summary>The masks about this operation.</summary>
    public PartnerMasks About(NamedOperation operation) => new(masks.Where(mask => mask.Concerns(operation)));

    /// <summary>Whether the whole operation is hidden.</summary>
    public bool Hide(NamedOperation operation) => About(operation).Any(mask => mask.Part.IsTheOperation);

    /// <summary>Whether this field of the operation is hidden, itself or by what holds it.</summary>
    public bool Hide(NamedOperation operation, FieldSpot field) => About(operation).Cover(field);

    /// <summary>Whether this example of the operation is hidden.</summary>
    public bool Hide(NamedOperation operation, string example) => About(operation).Any(mask => mask.Part.Covers(example));

    /// <summary>Whether one of them, all about one operation, covers this field of it.</summary>
    public bool Cover(FieldSpot field) => masks.Any(mask => mask.Part.Covers(field));

    /// <summary>Whether one of them, all about one operation, covers a field this one holds: a value given for the whole of it would show what is hidden.</summary>
    public bool CoverWithin(FieldSpot field) => masks.Any(mask => mask.Part is MaskedField { Field: var spot } && field.Holds(spot));

    /// <summary>Whether one of them, all about one operation, hides a part of its requests.</summary>
    public bool HideInRequests() => masks.Any(mask => mask.Part is MaskedField { Field: var spot } && MaskableField.StatusOf(spot.Place) is null);

    /// <summary>The fields of this operation they mask, by their place.</summary>
    internal IEnumerable<FieldSpot> FieldsOf(NamedOperation operation) => About(operation).Select(mask => mask.Part).OfType<MaskedField>().Select(part => part.Field);

    /// <summary>The operations masked whole, as they were named when they were.</summary>
    internal IEnumerable<NamedOperation> OperationsNamed() => masks.Where(mask => mask.Part.IsTheOperation).Select(mask => new NamedOperation(mask.Part.Operation, mask.Id));

    public IEnumerator<PartnerMask> GetEnumerator() => masks.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
