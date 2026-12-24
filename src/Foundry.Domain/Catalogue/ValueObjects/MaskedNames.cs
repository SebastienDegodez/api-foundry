namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names that would tell a partner what is masked (FR-602, NFR-07): those of the operations and of the fields hidden, but
/// those a partner still reads elsewhere. A text of the contract that writes one of them, in any usual form, tells it: it is
/// not shown at all, since no part of it could be cut without telling that something was. When in doubt, it is not shown.
/// </summary>
public sealed class MaskedNames
{
    private readonly HiddenOperations operations;
    private readonly HiddenWords words;

    private MaskedNames(HiddenOperations operations, HiddenWords words)
    {
        this.operations = operations;
        this.words = words;
    }

    /// <summary>
    /// The names these masks hide in this contract: their own, even when the contract no longer holds what they mask, and those
    /// of all they cover in it; but the name of no operation that stays visible, and of the fields of a masked operation, those
    /// alone no other operation shows.
    /// </summary>
    public static MaskedNames In(MaskableContract contract, PartnerMasks masks)
    {
        var (hidden, shown) = (contract.Where(operation => masks.Hide(operation.Named)), contract.Where(operation => !masks.Hide(operation.Named)).ToList());
        var left = FieldsLeftIn(shown, masks).ToList();
        IEnumerable<string> fields =
        [
            .. masks.Select(mask => mask.Part).OfType<MaskedField>().Select(part => part.Field.Name()),
            .. contract.SelectMany(operation => operation.FieldNamesHiddenBy(masks)),
            .. NameLetters.But(FieldsLeftIn(hidden, masks), left),
        ];
        return new(
            HiddenOperations.Of([.. masks.OperationsNamed(), .. hidden.Select(operation => operation.Named)], [.. shown.Select(operation => operation.Named)]),
            HiddenWords.Of(fields, left));
    }

    /// <summary>These names and those of the masked examples no operation shows: an example is not judged by them, its own name is not a text about another.</summary>
    public MaskedNames AndOfExamples(MaskableContract contract, PartnerMasks masks)
    {
        var shown = contract.Where(operation => !masks.Hide(operation.Named)).SelectMany(operation => operation.ExamplesLeftBy(masks)).ToList();
        var masked = masks.Select(mask => mask.Part).OfType<MaskedExample>().Select(part => part.Example);
        return new(operations, words.And(HiddenWords.Of(NameLetters.But(masked, shown), shown)));
    }

    /// <summary>These names and those of the fields these masks hide in the requests of these operations, even when a partner reads the same name elsewhere.</summary>
    internal MaskedNames AndOfRequests(IEnumerable<MaskableOperation> held, PartnerMasks masks)
    {
        List<MaskableOperation> read = [.. held];
        return new(operations, words.And(HiddenWords.Of(read.SelectMany(operation => operation.RequestFieldNamesHiddenBy(masks)), FieldsLeftIn(read, masks))));
    }

    /// <summary>These names but those of the fields these operations still hold, which tell nothing to who reads about them.</summary>
    public MaskedNames ButThoseLeftIn(IEnumerable<MaskableOperation> shown, PartnerMasks masks) => new(operations, words.But(FieldsLeftIn(shown, masks)));

    /// <summary>Whether this text writes one of them.</summary>
    public bool ToldBy(string text)
    {
        var written = WrittenText.Of(text);
        return operations.ToldBy(written) || words.ToldBy(written.Words);
    }

    private static IEnumerable<string> FieldsLeftIn(IEnumerable<MaskableOperation> operations, PartnerMasks masks) =>
        operations.SelectMany(operation => operation.FieldNamesLeftBy(masks));
}
