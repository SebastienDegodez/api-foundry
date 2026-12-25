namespace Foundry.Application.ClientGeneration;

/// <summary>
/// A contract Foundry imported for an SDK (EP-007): the API and its version, the repository and the commit its text is at, the
/// address of the mock the client aims at, and the changes this version brought whose migration guide is published.
/// </summary>
public sealed record SdkContractViewModel(string Api, string Version, string Repository, string Commit, string Mock)
{
    /// <summary>The changes whose guide is published, which the changelog of the SDK links to; none once a later version of the API is proposed, as on the portal.</summary>
    public IReadOnlyList<SdkGuidedChangeViewModel> Guides { get; init; } = [];
}

/// <summary>
/// A change of a contract, as <c>diff.classifier v1</c> names it: the operation (<c>POST /refunds</c>), the part of it
/// (<c>request</c> or the status of a response), the location there (<c>body</c>, <c>refundId</c>), then what changed: its kind
/// (<c>property</c>), its value, empty when it has none, and its sign (<c>removed</c>).
/// </summary>
public sealed record SdkGuidedChangeViewModel(string Operation, string Part, IReadOnlyList<string> Location, string Kind, string Value, string Sign);
