using Foundry.Api.Shared;
using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The « Changements » page of an API as JSON (FR-301, NFR-03): its comparisons, the most recent first, each with the
/// version in force and the version proposed, its state (<c>proposed</c> or <c>merged</c>, with the date of the merge),
/// the pull request that proposes it, the date of the comparison, whether the classification was unavailable, and its
/// changes by operation with the verdict of <c>diff.classifier v1</c>, unchanged; whether it is the first version of its
/// name, with nothing to compare, and its import date; the date of the last pass and whether it is stale (NFR-03). Each
/// comparison carries the replay of its version (FR-302), <c>null</c> while none was opened. For an Events API, <c>events</c>: each
/// operation is one side of a channel, and each comparison names what was not compared; for a GraphQL API, <c>graphQl</c>: each
/// operation is one of its schema, or a type they use; for a gRPC service, <c>grpc</c>: each
/// operation is one of its methods, or a message or an enumeration they use, and each change says what it does to the exchanges and to the code of a client.
/// </summary>
internal sealed record ApiChangesView(IReadOnlyList<VersionComparisonView> Comparisons, bool FirstVersion, DateTimeOffset? ImportedAt, DateTimeOffset? VerifiedAt, bool Stale, bool Events, bool GraphQl, bool Grpc, PageView Page)
{
    public static ApiChangesView Of(ApiChangesViewModel changes, Paging paging)
    {
        var (rows, page) = paging.Cut(changes.Comparisons);
        return new([.. rows.Select(VersionComparisonView.Of)], changes.FirstVersion, changes.ImportedAt, changes.VerifiedAt, changes.Stale, changes.Events, changes.GraphQl, changes.Grpc, page);
    }
}

/// <summary>One comparison of the « Changements » page as JSON.</summary>
internal sealed record VersionComparisonView(
    string CurrentVersion,
    string ProposedVersion,
    string State,
    DateTimeOffset? MergedAt,
    PullRequestView PullRequest,
    DateTimeOffset ComparedAt,
    bool Unavailable,
    IReadOnlyList<OperationChangesView> Operations,
    VersionReplayView? Replay,
    UncomparedPlacesViewModel NotCompared,
    string? ProposedApi,
    string? LeftAside)
{
    public static VersionComparisonView Of(VersionComparisonViewModel comparison) =>
        new(comparison.CurrentVersion, comparison.ProposedVersion, comparison.State, comparison.MergedAt,
            new PullRequestView(comparison.PullRequest.Repository, comparison.PullRequest.Number, comparison.PullRequest.Address.ToString(), comparison.PullRequest.Head),
            comparison.ComparedAt, comparison.Unavailable,
            [.. comparison.Operations.Select(operation => new OperationChangesView(operation.Operation, operation.Key,
                [.. operation.Changes.Select(change => new ApiChangeView(change.Part, change.Location, change.Kind, change.Value, change.Sign, change.Verdict, change.Guide, change.Effects))],
                operation.Consumers,
                operation.Samples is { } samples ? new TrafficSamplesView(samples.Samples, samples.Calls, samples.SampledAt) : null,
                operation.Replayed,
                operation.Channel,
                operation.GraphQl,
                operation.Grpc))],
            comparison.Replay is { } replay
                ? new VersionReplayView(replay.Address.ToString(), replay.OpenedAt, replay.Examples, replay.Withdrawn, replay.ImportedAt, replay.TestedAt)
                : null,
            comparison.NotCompared,
            comparison.ProposedApi,
            comparison.LeftAside);
}

/// <summary>The replay of a version proposed (FR-302), as JSON: its pull request, its examples, and since when they are on the mock.</summary>
/// <c>testedAt</c>: when the last replay test the team's CI launched was launched, <c>null</c> while none was read (EP-003-S05).
internal sealed record VersionReplayView(string Url, DateTimeOffset OpenedAt, int Examples, int Withdrawn, DateTimeOffset? ImportedAt, DateTimeOffset? TestedAt);

/// <summary>The pull request that proposes a version, as JSON.</summary>
internal sealed record PullRequestView(string Repository, int Number, string Url, string Head);

/// <summary>The changes of one operation, as JSON, and the services seen calling it, names only (FR-303).</summary>
/// <c>replayed</c>: what the last replay test found for the operation, counts only, <c>null</c> while it replayed nothing of it (EP-003-S05).
/// <c>channel</c>: the side of the channel it is, <c>null</c> for the operation of a REST API.
/// <c>graphQl</c>: what of the schema of a GraphQL API it is, <c>null</c> for that of another API.
/// <c>grpc</c>: what of a gRPC service it is, <c>null</c> for the operation of another API.
internal sealed record OperationChangesView(string Operation, string Key, IReadOnlyList<ApiChangeView> Changes, IReadOnlyList<string> Consumers, TrafficSamplesView? Samples, ReplayedImpactViewModel? Replayed, ChannelSideViewModel? Channel, SchemaElementViewModel? GraphQl, SchemaElementViewModel? Grpc);

/// <summary>
/// The traffic samples the replay writes for an operation (FR-302), as JSON: how many, the calls they represent and
/// when they were taken, counts only (NFR-02); <c>null</c> for an operation no replay sampled.
/// </summary>
internal sealed record TrafficSamplesView(int Samples, int Calls, DateTimeOffset SampledAt);

/// <summary>
/// One change as <c>diff.classifier v1</c> gives it, as JSON, with the migration guide of a breaking change, published or
/// not (FR-304); <c>null</c> for a compatible or risky change; for a gRPC service, what the change does to the exchanges and to the code.
/// </summary>
internal sealed record ApiChangeView(string Part, IReadOnlyList<string> Location, string Kind, string Value, string Sign, string Verdict, ChangeGuideViewModel? Guide, ChangeEffectsViewModel? Effects);
