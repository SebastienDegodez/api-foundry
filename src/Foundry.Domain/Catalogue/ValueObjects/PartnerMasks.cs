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

    /// <summary>Whether the whole operation is hidden.</summary>
    public bool Hide(NamedOperation operation) => About(operation).Any(mask => mask.Part.IsTheOperation);

    /// <summary>Whether this field of the operation is hidden, itself or by what holds it.</summary>
    public bool Hide(NamedOperation operation, FieldSpot field) => About(operation).Any(mask => mask.Part.Covers(field));

    /// <summary>Whether this example of the operation is hidden.</summary>
    public bool Hide(NamedOperation operation, string example) => About(operation).Any(mask => mask.Part.Covers(example));

    public IEnumerator<PartnerMask> GetEnumerator() => masks.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<PartnerMask> About(NamedOperation operation) => masks.Where(mask => mask.Concerns(operation));
}
