using System.Text.RegularExpressions;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names that would tell a partner what is masked (FR-602, NFR-07): those of the operations and of the fields hidden, but
/// those a partner still reads elsewhere. A text of the contract that writes one of them, whole and whatever its case, tells
/// it: it is not shown at all, since no part of it could be cut without telling that something was.
/// </summary>
public sealed class MaskedNames
{
    private readonly IReadOnlyList<string> operations;
    private readonly IReadOnlyList<string> fields;

    private MaskedNames(IEnumerable<string> operations, IEnumerable<string> fields)
    {
        this.operations = [.. operations];
        this.fields = [.. fields];
    }

    /// <summary>
    /// The names these masks hide in this contract: their own, even when the contract no longer holds what they mask, and those
    /// of all they cover in it; but the name of no operation that stays visible, and of the fields of a masked operation, those
    /// alone no other operation shows.
    /// </summary>
    public static MaskedNames In(MaskableContract contract, PartnerMasks masks)
    {
        var (hidden, shown) = (contract.Where(operation => masks.Hide(operation.Named)), contract.Where(operation => !masks.Hide(operation.Named)));
        return new(
            masks.Where(mask => mask.Part.IsTheOperation).Select(mask => mask.OperationName).Concat(NamesOf(hidden)).Except(NamesOf(shown), StringComparer.OrdinalIgnoreCase),
            [
                .. masks.Select(mask => mask.Part).OfType<MaskedField>().Select(part => part.Field.Name()),
                .. contract.SelectMany(operation => operation.FieldNamesHiddenBy(masks)),
                .. FieldsLeftIn(hidden, masks).Except(FieldsLeftIn(shown, masks), StringComparer.OrdinalIgnoreCase),
            ]);
    }

    /// <summary>These names but those of the fields these operations still hold, which tell nothing to who reads about them.</summary>
    public MaskedNames ButThoseLeftIn(IEnumerable<MaskableOperation> shown, PartnerMasks masks) =>
        new(operations, fields.Except(FieldsLeftIn(shown, masks), StringComparer.OrdinalIgnoreCase));

    /// <summary>Whether this text writes one of them.</summary>
    public bool ToldBy(string text) => operations.Any(name => Writes(text, OperationIn(name))) || fields.Any(name => Writes(text, FieldIn(name)));

    private static IEnumerable<string> NamesOf(IEnumerable<MaskableOperation> operations) => operations.SelectMany(operation => operation.OperationNames());

    private static IEnumerable<string> FieldsLeftIn(IEnumerable<MaskableOperation> operations, PartnerMasks masks) =>
        operations.SelectMany(operation => operation.FieldNamesLeftBy(masks));

    private static bool Writes(string text, string name) => Regex.IsMatch(text, name, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The name of an operation, not a longer one that starts or ends with it: <c>refunds</c> is not in <c>refunds.create</c>.</summary>
    private static string OperationIn(string name) => @"(?<![\w./])" + Regex.Escape(name) + @"(?![\w/]|\.\w)";

    /// <summary>The name of a field, wherever it is written: <c>city</c> is in <c>billing.city</c>, not in <c>capacity</c>.</summary>
    private static string FieldIn(string name) => @"(?<![\p{L}\p{Nd}])" + Regex.Escape(name) + @"(?![\p{L}\p{Nd}])";
}
