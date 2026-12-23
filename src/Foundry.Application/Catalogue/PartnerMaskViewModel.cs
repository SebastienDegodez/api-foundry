using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What a mask hides from the partners (FR-602), as its owner team reads it: the operation, by its verb and path (what the page
/// sends back to lift the mask) and by its name; for a field, its place, the status of the response when it is there, and its
/// path; for an example, its name. Neither a field nor an example: the whole operation.
/// </summary>
public sealed record PartnerMaskViewModel(string Operation, string Name, PartnerMaskedFieldViewModel? Field, string? Example)
{
    internal static PartnerMaskViewModel Of(PartnerMask mask) => new(
        mask.Part.Operation.Value,
        mask.OperationName,
        mask.Part is MaskedField field ? PartnerMaskedFieldViewModel.Of(field.Field) : null,
        (mask.Part as MaskedExample)?.Example);
}

/// <summary>A field at one place: <c>path</c>, <c>query</c>, <c>header</c>, <c>cookie</c> or <c>body</c>, or <c>response</c> with its status.</summary>
public sealed record PartnerMaskedFieldViewModel(string Place, string? Status, string Path)
{
    private const string Response = "response";

    internal static PartnerMaskedFieldViewModel Of(FieldSpot spot) =>
        MaskableField.StatusOf(spot.Place) is { } status ? new(Response, status, spot.Path) : new(spot.Place, null, spot.Path);
}

/// <summary>One decision of the journal of the masks: which API, who made it, when, what it masked, or lifted the mask of.</summary>
public sealed record PartnerMaskDecisionViewModel(ApiName Api, string By, DateTimeOffset At, PartnerMaskKind Kind, PartnerMaskViewModel Mask)
{
    internal static PartnerMaskDecisionViewModel Of(PartnerMaskDecision decision) =>
        new(decision.Api, decision.Trace.By.Name, decision.Trace.At, decision.Move.Kind, PartnerMaskViewModel.Of(decision.Mask));
}
