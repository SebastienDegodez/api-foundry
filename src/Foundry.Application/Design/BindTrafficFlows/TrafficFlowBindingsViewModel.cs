using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read Model of the Sources screen (zone 2, traffic mapping) and of the tab « Traffic coverage » of Quality (zone 5, unmatched
/// traffic), E2.4: each API the team space owns or shares, with the names that bind flows to it and the flows bound to it;
/// the flows no rule binds, in the order they first appeared, the first host of each service before the further ones, at
/// most <see cref="Listed"/>, the others counted in <c>Unlisted</c>; the exchanges a Collector exported without a service, which no label binds by its host; the
/// sources that did not answer.
/// </summary>
public sealed record TrafficFlowBindingsViewModel(
    ValueList<TrafficFlowBindingsViewModel.ApiCorrespondenceView> Apis,
    ValueList<TrafficFlowBindingsViewModel.UnmatchedFlowView> Unmatched,
    int Unlisted,
    int Unnamed,
    ValueList<string> Unreached)
{
    /// <summary>The unmatched flows, and the flows bound to one API, listed at most.</summary>
    public const int Listed = 100;

    /// <summary>
    /// One API, the names that bind flows to it, and the flows bound to it, at most <see cref="Listed"/>, the others
    /// counted in <c>Unlisted</c>.
    /// </summary>
    public sealed record ApiCorrespondenceView(
        string ApiName, string ApiVersion, ValueList<CorrespondenceView> Correspondences, ValueList<BoundFlowView> Flows, int Unlisted);

    /// <summary>
    /// A name that binds a flow, and its rule: <c>service-name</c>, <c>microcks-label</c> or <c>team-mapping</c>; or the
    /// host (<see cref="Host"/>) or the version (<see cref="Version"/>) the labels of the API ask for as well.
    /// </summary>
    public sealed record CorrespondenceView(string Rule, string Name)
    {
        public const string Host = "microcks-host";
        public const string Version = "microcks-version";
    }

    /// <summary>A flow bound to the API: its service, or its host when no service is named, the rule that bound it, its exchanges.</summary>
    public sealed record BoundFlowView(string Service, string Rule, int Exchanges);

    /// <summary>
    /// A flow no rule binds: its service, one host it was called on, its exchanges there, and the API a line of the team's
    /// <c>mappings.yaml</c> names for it when that API is not one the team may bind to (<c>Shop API 1.0</c>).
    /// </summary>
    public sealed record UnmatchedFlowView(string Service, string? Host, int Exchanges, string? UnknownApi);
}
