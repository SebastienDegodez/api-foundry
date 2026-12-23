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
    private readonly List<(CatalogueOperation Operation, MaskableOperation Maskable)> shown;

    internal MaskedDescription(CatalogueOperationDescription described, ApiExamples delivered, PartnerMasks masks)
    {
        this.described = described;
        this.masks = masks;
        var contract = Maskable(described, delivered);
        names = MaskedNames.In(contract, masks);
        shown = [.. described.Operations.Zip(contract).Where(operation => !masks.Hide(operation.Second.Named))];
    }

    /// <summary>The contract in force as its owner team may mask it: its operations, their fields, and their examples but those the traffic gave, which no partner sees.</summary>
    internal static MaskableContract Maskable(CatalogueOperationDescription described, ApiExamples delivered) =>
        MaskableContract.Of(described.Operations.Select(operation => new MaskableOperation(
            new NamedOperation(new OperationKey(operation.Key), operation.Id is { } id ? new OperationId(id) : null),
            new MaskableParts(
                [.. operation.Fields.Concat(operation.ResponseFields ?? []).Select(field => new MaskableField(SpotOf(field), field.Required))],
                [.. delivered.All.Where(example => example.Of(new OperationKey(operation.Key)) && !example.Observed()).Select(example => example.Example.Name)]))));

    /// <summary>What the contract says, but what is masked.</summary>
    internal CatalogueOperationDescription Shown() => new([.. shown.Select(operation => Shown(operation.Operation, operation.Maskable))])
    {
        Description = Untold(names.ButThoseLeftIn(shown.Select(operation => operation.Maskable), masks), described.Description),
    };

    /// <summary>These examples, but those masked, those of a masked operation and those whose name tells what is.</summary>
    internal PartnerExamples Shown(PartnerExamples examples) => PartnerExamples.Of(shown.SelectMany(operation => ShownOf(operation.Maskable, examples)));

    private IEnumerable<PartnerExample> ShownOf(MaskableOperation operation, PartnerExamples examples)
    {
        var told = names.ButThoseLeftIn([operation], masks);
        return examples.For(operation.Named.Key).Where(example => !masks.Hide(operation.Named, example.Example.Name) && !told.ToldBy(example.Example.Name));
    }

    private CatalogueOperation Shown(CatalogueOperation operation, MaskableOperation maskable)
    {
        var told = names.ButThoseLeftIn([maskable], masks);
        return operation with
        {
            Group = Untold(told, operation.Group),
            Fields = [.. operation.Fields.Where(field => !masks.Hide(maskable.Named, SpotOf(field)))],
            Description = Untold(told, operation.Description),
            ResponseFields = null,
        };
    }

    private static string? Untold(MaskedNames told, string? text) => text is not null && told.ToldBy(text) ? null : text;

    private static FieldSpot SpotOf(CatalogueField field) => new(field.Place, field.Name);
}
