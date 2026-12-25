namespace Foundry.Domain.Catalogue;

/// <summary>
/// The fields hidden at one place of an operation, its request or one of its responses, by their paths (FR-602): what an example
/// of the operation is compared with. A field is told by its path, never by its name alone, since the same name may be shown
/// elsewhere.
/// </summary>
public sealed class HiddenFields
{
    private readonly string place;
    private readonly IReadOnlyList<FieldSpot> fields;

    private HiddenFields(string place, IEnumerable<FieldSpot> fields)
    {
        this.place = place;
        this.fields = [.. fields.Where(field => field.Place == place)];
    }

    /// <summary>Those these masks, all about one operation, hide at this place.</summary>
    public static HiddenFields At(string place, PartnerMasks masks) => new(place, masks.Select(mask => mask.Part).OfType<MaskedField>().Select(part => part.Field));

    public bool Any() => fields.Count > 0;

    /// <summary>Whether the field of this path is one of them, or sits under one.</summary>
    public bool Hold(string path) => fields.Any(field => field.Holds(new FieldSpot(place, path)));

    /// <summary>Whether one of them is a property of the value at this path, at any depth, which is then an object.</summary>
    public bool AreInTheObject(string path) => Under(path).Any(rest => !IsOfAnItem(rest));

    /// <summary>Whether one of them is in the items of the value at this path, which is then an array.</summary>
    public bool AreInTheItems(string path) => Under(path).Any(IsOfAnItem);

    /// <summary>Whether one of them bears this name, in any usual form: a field the contract does not describe may then be it.</summary>
    public bool Bear(string name) => fields.Any(field => NameLetters.Of(field.Name()) == NameLetters.Of(name));

    private IEnumerable<string> Under(string path) =>
        fields.Where(field => field.Path.StartsWith(path, StringComparison.Ordinal)).Select(field => field.Path[path.Length..])
            .Where(rest => path.Length == 0 || rest.StartsWith('.') || IsOfAnItem(rest));

    private static bool IsOfAnItem(string rest) => rest.StartsWith("[]", StringComparison.Ordinal);
}
