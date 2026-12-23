namespace Foundry.Application.Catalogue;

/// <summary>
/// The parts of an operation partners see (FR-602): those of its fields and of its examples not masked yet; a field a request
/// requires is named, but cannot be masked.
/// </summary>
public sealed record MaskablePartsViewModel(string Operation, IReadOnlyList<MaskableFieldViewModel> Fields, IReadOnlyList<string> Examples);

/// <summary>A field the owner team may mask, unless a request requires it.</summary>
public sealed record MaskableFieldViewModel(PartnerMaskedFieldViewModel Field, bool Required);
