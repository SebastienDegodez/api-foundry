using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// One comparison of the « Changements » page (FR-301, NFR-03): the version in force and the version a pull request
/// proposes (« v2.4.1 → v3.0.0 »), its state (<c>proposed</c>, or <c>merged</c> with the date the forge gives), the pull
/// request that proposes it, when it was compared, whether the classification was unavailable, and its changes grouped by
/// operation.
/// </summary>
public sealed record VersionComparisonViewModel(
    string CurrentVersion,
    string ProposedVersion,
    string State,
    DateTimeOffset? MergedAt,
    ProposingPullRequestViewModel PullRequest,
    DateTimeOffset ComparedAt,
    bool Unavailable,
    IReadOnlyList<OperationChangesViewModel> Operations)
{
    /// <summary>The name of the API in the version proposed when it is another one: the next version of a gRPC service; none otherwise.</summary>
    public string? ProposedApi { get; init; }

    /// <summary>The other service the same pull request touches, whose comparison is not shown; none when it touches no other.</summary>
    public string? LeftAside { get; init; }

    /// <summary>What was not compared, in an Events contract, a GraphQL schema or the files of a gRPC service.</summary>
    public UncomparedPlacesViewModel NotCompared { get; init; } = UncomparedPlacesViewModel.None;

    /// <summary>The replay of the version proposed (FR-302); none while no replay pull request was opened for it.</summary>
    public VersionReplayViewModel? Replay { get; init; }

    /// <summary>Whether it changes the contract without changing its version.</summary>
    internal bool KeepsItsVersion => CurrentVersion == ProposedVersion;

    /// <summary>The state of a comparison whose pull request is still open.</summary>
    public const string Proposed = "proposed";

    /// <summary>The state of a comparison whose pull request was merged, kept until the next version.</summary>
    public const string Merged = "merged";

    /// <summary>
    /// The same comparison, each operation with the services seen calling it in the traffic of the version in force, names
    /// only (FR-303, NFR-02).
    /// </summary>
    public VersionComparisonViewModel CalledBy(OperationConsumers consumers) => this with
    {
        Operations = [.. Operations.Select(operation => operation with { Consumers = [.. consumers.CallersOf(new OperationKey(operation.Key)).Select(service => service.Text)] })],
    };

    /// <summary>
    /// The same comparison, each operation the replay of its version sampled with its samples, the calls they represent
    /// and when they were taken, counts only (FR-302, NFR-02); as it is while no replay sampled it.
    /// </summary>
    public VersionComparisonViewModel SampledBy(VersionReplay? replay) => replay?.Selection.Traffic is { SampledAt: { } at } traffic
        ? this with
        {
            Operations = [.. Operations.Select(operation => traffic.Of(new OperationKey(operation.Key)) is { } sampled
                ? operation with { Samples = new TrafficSamplesViewModel(sampled.Sampled.Names.Count, sampled.Sampled.Calls, at) }
                : operation)],
        }
        : this;

    /// <summary>
    /// The same comparison, each operation the last replay test of its version replayed with what it found, counts only
    /// (FR-302, NFR-02); as it is while no test was read (Q2: « pas encore rejoué »).
    /// </summary>
    public VersionComparisonViewModel ReplayedBy(VersionReplay? replay) => replay?.Test is { } test
        ? this with
        {
            Operations = [.. Operations.Select(operation => test.Of(new OperationKey(operation.Key)) is { } found
                ? operation with { Replayed = ReplayedImpactViewModel.Of(found) }
                : operation)],
        }
        : this;

    /// <summary>The comparison as the page shows it, its changes as <c>diff.classifier v1</c> gave them.</summary>
    public static VersionComparisonViewModel Of(VersionComparison comparison) => Of(comparison, _ => null);

    /// <summary>
    /// The comparison as the page shows it, each breaking change with the guide <paramref name="guideOf"/> gives it
    /// (FR-304); a compatible or risky change with none.
    /// </summary>
    public static VersionComparisonViewModel Of(VersionComparison comparison, Func<NamedChange, ChangeGuideViewModel?> guideOf)
    {
        var (subject, outcome) = comparison;
        var key = subject.PullRequest.Key;
        var state = outcome.Findings.State;
        return new(
            outcome.Basis.Versions.Current.Value,
            outcome.Basis.Versions.Proposed.Value,
            state.IsMerged() ? Merged : Proposed,
            state.MergedAt,
            new ProposingPullRequestViewModel(key.Repository.Value, key.Number.Value, subject.PullRequest.Head.Address, subject.PullRequest.Head.Commit.Text),
            state.ComparedAt,
            outcome.Findings.Operations.Unavailable,
            [.. outcome.Findings.Operations.Select(operation => OperationChangesViewModel.Of(operation, guideOf))])
        {
            ProposedApi = outcome.Basis.Versions.ProposedAs?.Value,
            LeftAside = outcome.Basis.Versions.LeftAside?.Value,
            NotCompared = UncomparedPlacesViewModel.Of(outcome.Findings.Operations.NotCompared),
        };
    }
}

/// <summary>
/// What a comparison of an Events contract, of a GraphQL schema or of a gRPC service did not compare: each place as a change is placed, with its channel
/// and why (<c>format</c> with <c>Avro</c>, <c>elsewhere</c> with the reference the contract does not hold, <c>unsaid</c> for a channel
/// without direction); of a schema or of a service, each type it names without declaring it (<c>undeclared</c>), once; and how many others are not named.
/// </summary>
public sealed record UncomparedPlacesViewModel(IReadOnlyList<UncomparedPlaceOfChangesViewModel> Places, int Others)
{
    public static UncomparedPlacesViewModel None { get; } = new([], 0);

    public static UncomparedPlacesViewModel Of(UncomparedPlaces places) => new(
        [
            .. places.Named.Where(place => TypeOf(place) is null).Select(place => Viewed(place, place.Site.Place.Location)),
            .. places.Named.Where(place => TypeOf(place) is not null).DistinctBy(place => place.Operation).Select(place => Viewed(place, [TypeOf(place)!])),
        ],
        places.Others);

    private static UncomparedPlaceOfChangesViewModel Viewed(UncomparedPlace place, IReadOnlyList<string> location) =>
        new(ChannelSideViewModel.Of(place.Operation), location, place.Site.Facet.Kind.Text, place.Site.Facet.Value.Text);

    /// <summary>The name of the type of a GraphQL schema or of a gRPC service this place is; none for another API.</summary>
    private static string? TypeOf(UncomparedPlace place) => SchemaElement.Of(place.Operation)?.Name;
}

/// <summary>One place that was not compared: its channel, its message and what of it, or its type, why, and the language or the reference that explains it.</summary>
public sealed record UncomparedPlaceOfChangesViewModel(ChannelSideViewModel? Channel, IReadOnlyList<string> Location, string Kind, string Value);

/// <summary>One side of a channel of an Events API: its address, and whether the API <c>sends</c> or <c>receives</c> there, or <c>unsaid</c>.</summary>
public sealed record ChannelSideViewModel(string Address, string Direction)
{
    /// <summary>The side of a channel this operation is; none for the operation of a REST API.</summary>
    public static ChannelSideViewModel? Of(OperationKey operation) => ChannelSide.Of(operation) is { } side ? new(side.Address, side.Direction) : null;
}

/// <summary>
/// What of a GraphQL schema or of a gRPC service changes, and its name: a <c>query</c>, a <c>mutation</c>, a <c>subscription</c> or a
/// <c>type</c>; a <c>method</c>, a <c>message</c> or an <c>enum</c>. For a type, the first operations that lead to it (<c>QUERY film</c>,
/// <c>CreateRefund</c>), and how many others.
/// </summary>
public sealed record SchemaElementViewModel(string Kind, string Name, IReadOnlyList<string> Calls, int OtherCalls)
{
    /// <summary>How many operations are named: a person reads no more of them.</summary>
    private const int Most = 20;

    /// <summary>The element of a GraphQL schema this operation is; none for that of another API.</summary>
    public static SchemaElementViewModel? OfGraphQl(OperationName operation) => Of(SchemaElement.OfGraphQl(operation.Key), operation.Identifier?.Others ?? []);

    /// <summary>The element of a gRPC service this operation is; none for that of another API.</summary>
    public static SchemaElementViewModel? OfGrpc(OperationName operation) => Of(SchemaElement.OfGrpc(operation.Key), operation.Identifier?.Others ?? []);

    private static SchemaElementViewModel? Of(SchemaElement? element, ValueList<string> calls) =>
        element is null ? null : new(element.Kind, element.Name, [.. calls.Take(Most)], Math.Max(calls.Count - Most, 0));
}

/// <summary>The pull request that proposes a version: its repository, its number, its address and its head commit.</summary>
public sealed record ProposingPullRequestViewModel(string Repository, int Number, Uri Address, string Head);

/// <summary>
/// The changes of one operation, named by its identifier (<c>refunds.create</c>) when the contract gives one, and by its
/// verb and path (<c>POST /refunds</c>) as <c>diff.classifier v1</c> names it.
/// </summary>
public sealed record OperationChangesViewModel(string Operation, string Key, IReadOnlyList<ApiChangeViewModel> Changes)
{
    /// <summary>The side of the channel it is, of an Events API; none for the operation of a REST API.</summary>
    public ChannelSideViewModel? Channel { get; init; }

    /// <summary>What of the schema it is, of a GraphQL API; none for the operation of another API.</summary>
    public SchemaElementViewModel? GraphQl { get; init; }

    /// <summary>What of a gRPC service it is; none for the operation of another API.</summary>
    public SchemaElementViewModel? Grpc { get; init; }

    /// <summary>
    /// The services seen calling the operation in the traffic the last pass kept for the version in force, by name, names
    /// only, their order telling nothing of their calls (FR-303, NFR-02); none for an operation nobody called: « aucun
    /// consommateur vu dans le trafic ».
    /// </summary>
    public IReadOnlyList<string> Consumers { get; init; } = [];

    /// <summary>
    /// The traffic samples the replay of the version proposed writes for this operation, counts only (FR-302, NFR-02);
    /// none for an operation no replay sampled.
    /// </summary>
    public TrafficSamplesViewModel? Samples { get; init; }

    /// <summary>
    /// What the last replay test of the version proposed found for this operation, counts only (FR-302, NFR-02); none while
    /// no test replayed anything of it: « pas encore rejoué ».
    /// </summary>
    public ReplayedImpactViewModel? Replayed { get; init; }

    /// <summary>The operation and its changes, each breaking one with the guide <paramref name="guideOf"/> gives it.</summary>
    public static OperationChangesViewModel Of(ChangedOperation operation, Func<NamedChange, ChangeGuideViewModel?> guideOf) =>
        new(operation.Name.Shown(), operation.Name.Key.Value, [.. operation.Changes.Select(change => ApiChangeViewModel.Of(operation.Name, change) with
        {
            Guide = change.IsBreaking() ? guideOf(new NamedChange(operation.Name, change)) : null,
        })])
        {
            Channel = ChannelSideViewModel.Of(operation.Key()),
            GraphQl = SchemaElementViewModel.OfGraphQl(operation.Name),
            Grpc = SchemaElementViewModel.OfGrpc(operation.Name),
        };
}

/// <summary>
/// One change, as <c>diff.classifier v1</c> gives it, unchanged: its part (<c>request</c> or the response status), its
/// location, its kind, its value, its sign (<c>removed</c>, <c>added</c>) and its verdict (<c>breaking</c>,
/// <c>compatible</c>, <c>risky</c>).
/// </summary>
public sealed record ApiChangeViewModel(string Part, IReadOnlyList<string> Location, string Kind, string Value, string Sign, string Verdict)
{
    /// <summary>
    /// The migration guide of a breaking change on the « Changements » page, published or not (FR-304); none for a
    /// compatible or risky change, and none where the change is the subject of a guide itself (<see cref="MigrationGuideViewModel"/>).
    /// </summary>
    public ChangeGuideViewModel? Guide { get; init; }

    /// <summary>What the change does to the exchanges and to the code of a client of a gRPC service; none for another API.</summary>
    public ChangeEffectsViewModel? Effects { get; init; }

    /// <summary>The change as <c>diff.classifier v1</c> gave it.</summary>
    public static ApiChangeViewModel Of(OperationChange change)
    {
        var ((place, facet), (sign, verdict)) = change;
        return new(place.Part.Text, place.Location, facet.Kind.Text, facet.Value.Text, sign.Text, verdict.Text);
    }

    /// <summary>The change of this operation, with what it does to a client when it is one of a gRPC service.</summary>
    public static ApiChangeViewModel Of(OperationName operation, OperationChange change)
    {
        var told = Of(change);
        return told with { Effects = ChangeEffectsViewModel.Of(operation.Key, told) };
    }
}

/// <summary>
/// The replay of a version proposed (FR-302): the address of its pull request and when it was opened, how many verified
/// examples it writes, how many were left out because their operation is removed (Q1), and since when they are available
/// on the mock of the version replayed, none while they are not.
/// </summary>
public sealed record VersionReplayViewModel(Uri Address, DateTimeOffset OpenedAt, int Examples, int Withdrawn, DateTimeOffset? ImportedAt)
{
    /// <summary>When the last replay test the team's CI launched in Microcks was launched; none while none was read.</summary>
    public DateTimeOffset? TestedAt { get; init; }

    /// <summary>The replay as the page shows it; none when none was opened.</summary>
    public static VersionReplayViewModel? Of(VersionReplay? replay) => replay is null
        ? null
        : new(replay.Opening.Address, replay.Opening.OpenedAt, replay.Selection.Examples.Count, replay.Selection.Withdrawn, replay.ImportedAt)
        {
            TestedAt = replay.Test?.TestedAt,
        };
}

/// <summary>
/// The traffic samples of an operation in the replay of a version proposed (FR-302, NFR-02): how many it writes, how
/// many calls they represent, and when they were taken; no sample and no call for an operation of no traffic observed.
/// Counts only, never a value.
/// </summary>
public sealed record TrafficSamplesViewModel(int Samples, int Calls, DateTimeOffset SampledAt);

/// <summary>
/// What the last replay test found for an operation (FR-302, NFR-02): the examples replayed and those that fail, the traffic
/// samples replayed, those refused and the calls the refused ones represent. Counts only, never a value.
/// </summary>
public sealed record ReplayedImpactViewModel(int Examples, int FailedExamples, int Samples, int RefusedSamples, long RefusedCalls)
{
    /// <summary>What a replay test found for an operation, as the page shows it.</summary>
    public static ReplayedImpactViewModel Of(OperationReplay replay)
    {
        var ((examples, failed), ((samples, refused), calls)) = replay;
        return new(examples, failed, samples, refused, calls);
    }
}
