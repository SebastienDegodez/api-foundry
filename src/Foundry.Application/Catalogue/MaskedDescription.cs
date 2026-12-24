using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The contract of an API as a view written for people outside the company holds it (FR-602, NFR-07): without the operations,
/// the fields and the examples its owner team masked, and without any text that would name one of them
/// (<see cref="MaskedNames"/>): a description or a group is left out whole, an example whose name tells it too. The fields of
/// the responses, kept to be masked, are never in such a view. Applied where the view is written, never where it is read.
/// </summary>
internal sealed class MaskedDescription
{
    private readonly CatalogueOperationDescription described;
    private readonly PartnerMasks masks;
    private readonly MaskedNames names;
    private readonly MaskedNames texts;
    private readonly OpenPart open;
    private readonly List<(CatalogueOperation Operation, MaskableOperation Maskable)> shown;

    internal MaskedDescription(CatalogueOperationDescription described, ApiExamples delivered, PartnerMasks put)
    {
        this.described = described;
        var contract = Maskable(described, delivered);
        open = OpenPart.Of(contract, put);
        masks = contract.Followed(put);
        names = MaskedNames.In(contract, masks);
        texts = names.AndOfExamples(contract, masks);
        shown = [.. described.Operations.Zip(contract).Where(operation => !masks.Hide(operation.Second.Named))];
    }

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
    internal CatalogueOperationDescription Shown() => new([.. shown.Select(operation => Shown(operation.Operation, operation.Maskable))])
    {
        Description = Untold(texts.ButThoseLeftIn(shown.Select(operation => operation.Maskable), masks), described.Description),
    };

    /// <summary>The breaking changes of these the partners read, each with what of its published guide names nothing masked nor internal (FR-609).</summary>
    internal IEnumerable<PartnerChange> Shown(IEnumerable<PublishedChange> published, InternalNames internals, ApiExamples delivered) => open.Shown(published, internals, delivered);

    /// <summary>The names the partners read of the API: its operations, by their <c>operationId</c>, their path and each part of it, and their fields.</summary>
    internal IEnumerable<string> Names() => Shown().Operations.SelectMany(operation => (string[])
        [operation.Key, .. operation.Key.Split([' ', '/'], StringSplitOptions.RemoveEmptyEntries), operation.Name, .. operation.Fields.Select(field => field.Name)]);

    /// <summary>These examples, but those masked, those of a masked operation and those whose name tells what is.</summary>
    internal PartnerExamples Shown(PartnerExamples examples) => PartnerExamples.Of(shown.SelectMany(operation => ShownOf(operation.Maskable, examples)));

    /// <summary>
    /// How many texts no partner reads because they name what is masked: the description of the API, those of its operations,
    /// their groups, and the examples of these by their name. The owner team alone is told: a common word masks many.
    /// </summary>
    internal int Withheld(PartnerExamples examples)
    {
        var view = Shown();
        var operations = shown.Select(operation => operation.Operation).ToList();
        return Told([described.Description, .. operations.Select(operation => operation.Description)], [view.Description, .. view.Operations.Select(operation => operation.Description)])
            + Told(operations.Select(operation => operation.Group).Distinct(), view.Operations.Select(operation => operation.Group).Distinct())
            + shown.Sum(operation => LeftOf(operation.Maskable, examples).Count()) - Shown(examples).All.Count;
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
        return operation with
        {
            Group = Untold(told, operation.Group),
            Fields = [.. operation.Fields.Where(field => !about.Cover(SpotOf(field)))],
            Description = Untold(told, operation.Description),
        };
    }

    private static string? Untold(MaskedNames told, string? text) => text is not null && told.ToldBy(text) ? null : text;

    private static FieldSpot SpotOf(CatalogueField field) => new(field.Place, field.Name);
}
