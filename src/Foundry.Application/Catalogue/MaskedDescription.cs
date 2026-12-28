using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The contract of an API as a view written for people outside the company holds it (FR-602, NFR-07): without the operations,
/// the fields and the examples its owner team masked, and without any text that would name one of them
/// (<see cref="MaskedNames"/>): a description, a group or a rule of a field is left out whole, an example whose name tells it too.
/// Applied where the view is written, never where it is read.
/// </summary>
internal sealed class MaskedDescription
{
    private readonly CatalogueOperationDescription described;
    private readonly PartnerMasks masks;
    private readonly MaskedNames names;
    private readonly MaskedNames texts;
    private readonly List<(CatalogueOperation Operation, MaskableOperation Maskable)> shown;

    internal MaskedDescription(CatalogueOperationDescription described, ApiExamples delivered, PartnerMasks put)
    {
        this.described = described;
        var contract = Maskable(described, delivered);
        Changes = OpenPart.Of(contract, put);
        masks = contract.Followed(put);
        names = MaskedNames.In(contract, masks);
        texts = names.AndOfExamples(contract, masks);
        shown = [.. described.Operations.Zip(contract).Where(operation => !masks.Hide(operation.Second.Named))];
    }

    /// <summary>What decides which of its breaking changes the partners read (FR-609).</summary>
    internal OpenPart Changes { get; }

    /// <summary>The contract in force as its owner team may mask it: its operations, their fields, and their examples but those the traffic gave, which no partner sees.</summary>
    internal static MaskableContract Maskable(CatalogueOperationDescription described, ApiExamples delivered)
    {
        var answers = described.Answers.ToLookup(answer => answer.Operation);
        return MaskableContract.Of(described.Operations.Select(operation => new MaskableOperation(
            new NamedOperation(new OperationKey(operation.Key), operation.Id is { } id ? new OperationId(id) : null),
            new MaskableParts(
                [
                    .. operation.Fields.Select(field => new MaskableField(SpotOf(field), field.Required)),
                    .. answers[operation.Key].SelectMany(answer => answer.Fields.Select(field => new MaskableField(new FieldSpot(MaskableField.PlaceOf(answer.Status), field), false))),
                ],
                [.. delivered.All.Where(example => example.Of(new OperationKey(operation.Key)) && !example.Observed()).Select(example => example.Example.Name)]))));
    }

    /// <summary>What the contract says, but what is masked.</summary>
    internal CatalogueOperationDescription Shown()
    {
        var told = texts.ButThoseLeftIn(shown.Select(operation => operation.Maskable), masks);
        return new([.. shown.Select(operation => Shown(operation.Operation, operation.Maskable))])
        {
            Description = Untold(told, described.Description),
            License = Untold(told, described.License?.Text) is null ? null : described.License,
            Answers = [.. shown.SelectMany(operation => ShownAnswersOf(operation.Maskable))],
        };
    }

    /// <summary>These examples, but those masked, those of a masked operation and those whose name tells what is.</summary>
    internal PartnerExamples Shown(PartnerExamples examples) => PartnerExamples.Of(shown.SelectMany(operation => ShownOf(operation.Maskable, examples)));

    /// <summary>
    /// The operations of the mock of a company (FR-604), each with its masks, its examples that are read as those of the page
    /// (<see cref="Shown(PartnerExamples)"/>), and what a text of it may not name: what is masked, and these names.
    /// </summary>
    internal IReadOnlyList<PartnerMockOperation> OfMock(OpenExamples examples, InternalNames internals) =>
        [.. shown.Select(operation => OfMock(operation.Maskable, examples, internals))];

    /// <summary>
    /// The names no type of the client of a company may cite: the fields and the operations masked, and these names; but a word it
    /// reads in the paths, the names, the fields or the groups of the operations, or in these texts. The verb of an operation is no such word: « post » may be a team.
    /// </summary>
    internal WithheldTypeNames TypeNames(InternalNames internals, IEnumerable<string> read) =>
        WithheldTypeNames.Of(names, internals, [.. read, .. Shown().Operations.SelectMany(WordsOf)]);

    /// <summary>
    /// How many texts no partner reads because they name what is masked: the description and the licence of the API, the descriptions of its operations and of their
    /// responses, the accesses that open them, what their fields write beside their names, their groups, and the examples of these by their name. The owner team alone is told: a common word masks many.
    /// </summary>
    internal int Withheld(PartnerExamples examples)
    {
        var view = Shown();
        var operations = shown.Select(operation => operation.Operation).ToList();
        return Told([described.Description, described.License?.Text, .. operations.Select(operation => operation.Description)], [view.Description, view.License?.Text, .. view.Operations.Select(operation => operation.Description)])
            + Told(shown.SelectMany(operation => AnswersOf(operation.Maskable)).Select(answer => answer.Body?.Description), view.Answers.Select(answer => answer.Body?.Description))
            + Told(shown.SelectMany(operation => FieldsLeftIn(operation.Operation, operation.Maskable)).SelectMany(TextsOf), view.Operations.SelectMany(operation => operation.Fields).Concat(view.Answers.SelectMany(answer => answer.Body?.Fields ?? [])).SelectMany(TextsOf))
            + operations.Count(operation => operation.Security is not null) - view.Operations.Count(operation => operation.Security is not null)
            + Told(operations.Select(operation => operation.Group).Distinct(), view.Operations.Select(operation => operation.Group).Distinct())
            + shown.Sum(operation => LeftOf(operation.Maskable, examples).Count()) - Shown(examples).All.Count;
    }

    private PartnerMockOperation OfMock(MaskableOperation operation, OpenExamples examples, InternalNames internals)
    {
        var told = texts.ButThoseLeftIn([operation], masks);
        var read = ShownOf(operation, examples.Verified).Select(example => example.Example).ToHashSet();
        return new PartnerMockOperation(operation.Named.Key, masks.About(operation.Named), text => told.ToldBy(text) || internals.ToldBy(text),
            [.. examples.Requests.Where(request => read.Contains(request.ExampleOf()))]);
    }

    private static int Told(IEnumerable<string?> written, IEnumerable<string?> left) => written.OfType<string>().Count() - left.OfType<string>().Count();

    private IEnumerable<PartnerExample> LeftOf(MaskableOperation operation, PartnerExamples examples) =>
        examples.For(operation.Named.Key).Where(example => !masks.Hide(operation.Named, example.Example.Name));

    private IEnumerable<PartnerExample> ShownOf(MaskableOperation operation, PartnerExamples examples)
    {
        var told = names.ButThoseLeftIn([operation], masks);
        return LeftOf(operation, examples).Where(example => !told.ToldBy(example.Example.Name));
    }

    private CatalogueOperation Shown(CatalogueOperation operation, MaskableOperation maskable)
    {
        var (told, about) = (texts.ButThoseLeftIn([maskable], masks), masks.About(maskable.Named));
        var silent = AccessWords.NamesIn(operation.Security ?? []).Any(told.ToldBy);
        return operation with
        {
            Group = Untold(told, operation.Group),
            Security = silent ? null : operation.Security,
            SecurityOptional = !silent && operation.SecurityOptional,
            Fields = [.. LeftBy(about, operation.Fields).Select(field => Untold(told, about, field))],
            Description = Untold(told, operation.Description),
        };
    }

    /// <summary>The responses of the operation, but their masked fields and a description that would name what is masked.</summary>
    private IEnumerable<CatalogueAnswer> ShownAnswersOf(MaskableOperation maskable)
    {
        var (told, about) = (texts.ButThoseLeftIn([maskable], masks), masks.About(maskable.Named));
        return AnswersOf(maskable).Select(answer => answer with
        {
            Fields = [.. answer.Fields.Where(field => !about.Cover(new FieldSpot(MaskableField.PlaceOf(answer.Status), field)))],
            Body = answer.Body is { } body
                ? body with { Fields = [.. LeftBy(about, body.Fields).Select(field => Untold(told, about, field))], Description = Untold(told, body.Description) }
                : null,
        });
    }

    private IEnumerable<CatalogueAnswer> AnswersOf(MaskableOperation maskable) => described.Answers.Where(answer => answer.Operation == maskable.Named.Key.Value);

    private static IEnumerable<string> WordsOf(CatalogueOperation operation) =>
        ((string?[])[operation.Key[(operation.Key.IndexOf(' ', StringComparison.Ordinal) + 1)..], operation.Id, operation.Group, .. operation.Fields.Select(field => field.Name)]).OfType<string>();

    /// <summary>The fields of the request and of the responses of an operation, but those masked.</summary>
    private IEnumerable<CatalogueField> FieldsLeftIn(CatalogueOperation operation, MaskableOperation maskable) =>
        LeftBy(masks.About(maskable.Named), operation.Fields.Concat(AnswersOf(maskable).SelectMany(answer => answer.Body?.Fields ?? [])));

    private static IEnumerable<CatalogueField> LeftBy(PartnerMasks about, IEnumerable<CatalogueField> fields) => fields.Where(field => !about.Cover(SpotOf(field)));

    /// <summary>What the contract writes of a field beside its name, its values as one text: one that names what is masked hides them all.</summary>
    private static IEnumerable<string?> TextsOf(CatalogueField field) =>
        [field.Rules.Values.Count > 0 ? string.Join('\n', field.Rules.Values) : null, field.Rules.Pattern, field.Type.Format, field.Type.Unit, .. field.Meaning?.Texts() ?? []];

    /// <summary>The field without what would name what is masked, nor the values given for the whole of it when a part of it is.</summary>
    private static CatalogueField Untold(MaskedNames told, PartnerMasks about, CatalogueField field) => field with
    {
        Type = field.Type with { Format = Untold(told, field.Type.Format), Unit = Untold(told, field.Type.Unit) },
        Rules = field.Rules with { Values = field.Rules.Values.Any(told.ToldBy) ? [] : field.Rules.Values, Pattern = Untold(told, field.Rules.Pattern) },
        Meaning = (about.CoverWithin(SpotOf(field)) ? field.Meaning?.WithoutValues() : field.Meaning)?.Without(told.ToldBy),
    };

    private static string? Untold(MaskedNames told, string? text) => text is not null && told.ToldBy(text) ? null : text;

    private static FieldSpot SpotOf(CatalogueField field) => new(field.Place, field.Name);
}
