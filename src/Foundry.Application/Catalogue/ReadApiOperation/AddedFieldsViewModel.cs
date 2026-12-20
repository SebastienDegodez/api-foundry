namespace Foundry.Application.Catalogue;

/// <summary>
/// The fields the version in force added to the request of an operation, as the merged comparison that delivered it found
/// them (EP-001-S23, FR-301): that version and each field by its place (<c>body</c>, <c>query</c>…) and its name.
/// </summary>
public sealed record AddedFieldsViewModel(string Version, IReadOnlyList<AddedFieldViewModel> Fields);

/// <summary>A field added to the request of an operation: where it stands and its name (<c>body</c>, <c>metadata</c>).</summary>
public sealed record AddedFieldViewModel(string Place, string Name);
