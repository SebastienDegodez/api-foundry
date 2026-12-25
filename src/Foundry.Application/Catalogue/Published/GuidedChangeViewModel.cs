namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// A change whose migration guide is published (FR-304), as <c>diff.classifier v1</c> named it: its operation (<c>POST /refunds</c>),
/// its part (<c>request</c> or the status of a response), its location there, its kind, its value, empty when it has none, and its sign.
/// </summary>
public sealed record GuidedChangeViewModel(string Operation, string Part, IReadOnlyList<string> Location, string Kind, string Value, string Sign);
