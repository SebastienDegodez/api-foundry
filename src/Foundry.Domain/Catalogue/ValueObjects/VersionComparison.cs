using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The version a pull request proposes, compared with the version in force by <c>diff.classifier v1</c> (FR-301, NFR-03):
/// which API and which pull request, what was compared and what was found, dated by the pass that compared it.
/// </summary>
public sealed record VersionComparison(ComparisonSubject Subject, ComparisonOutcome Outcome)
{
    /// <summary>The most recent first, then by API, repository and number of pull request.</summary>
    internal static IComparer<VersionComparison> MostRecentFirst { get; } = Comparer<VersionComparison>.Create((one, other) => one.CompareWith(other));

    public ApiName Api() => Subject.Api;

    public DateTimeOffset ComparedAt() => State().ComparedAt;

    public bool IsMerged() => State().IsMerged();

    /// <summary>When its pull request was merged; none while it is not.</summary>
    internal DateTimeOffset? MergedAt() => State().MergedAt;

    /// <summary>Whether this version of an API is one of the two this comparison compares (FR-305).</summary>
    public bool Compares(ApiIdentity version) => version == Replayed() || version == new ApiIdentity(Api(), Versions().Current);

    /// <summary>The version it proposes, under the name Microcks gives it, that of its API but for a gRPC service: the version a replay replays (FR-302).</summary>
    public ApiIdentity Replayed() => new(Versions().ProposedAs ?? Api(), Versions().Proposed);

    /// <summary>Whether it tells of this API: it is the one compared, or the name of the version proposed.</summary>
    internal bool Tells(ApiName api) => Api() == api || Replayed().Name == api;

    /// <summary>Whether it tells of one of these APIs.</summary>
    internal bool TellsOfOne(IReadOnlySet<ApiName> names) => names.Contains(Api()) || names.Contains(Replayed().Name);

    /// <summary>The same comparison, telling that its pull request touches this other service too; none when it touches no other.</summary>
    public VersionComparison LeavingAside(ApiName? other) =>
        this with { Outcome = Outcome with { Basis = Outcome.Basis with { Versions = Versions() with { LeftAside = other } } } };

    /// <summary>The same comparison, which names none of these APIs as left aside.</summary>
    internal VersionComparison Untold(IReadOnlySet<ApiName> names) => Versions().LeftAside is { } other && names.Contains(other) ? LeavingAside(null) : this;

    /// <summary>Whether it changes the contract without changing its version, as a GraphQL API often does.</summary>
    internal bool KeepsItsVersion() => Versions().Current == Versions().Proposed;

    /// <summary>The operations the version it proposes removes (Q1).</summary>
    public IReadOnlySet<OperationKey> RemovedOperations() => Outcome.Findings.Operations.Removed();

    /// <summary>The operations the version proposed changes and keeps (FR-302): those its replay samples.</summary>
    public IReadOnlyList<OperationKey> TouchedOperations() => Outcome.Findings.Operations.Touched();

    /// <summary>
    /// The operations it breaks (Q2: at least one breaking change), each with the services seen calling it in the traffic of
    /// the version in force (FR-303).
    /// </summary>
    public NoticedOperations BreakingOperationsCalledBy(OperationConsumers consumers) =>
        NoticedOperations.Of(Outcome.BreakingOperations().Select(operation => operation.CalledBy(consumers)));

    /// <summary>The operations it changes, by name, in the order of its changes (FR-303).</summary>
    public IEnumerable<OperationName> ChangedOperations() => Outcome.Findings.Operations.Select(operation => operation.Name);

    /// <summary>The proposal it compares and its versions, as a notice to the consumers names them (FR-303).</summary>
    public NoticedVersion VersionToNotice() => new(new VersionProposal(Api(), PullRequest()), Outcome.Versions());

    /// <summary>Whether its pull request is one of this repository.</summary>
    public bool IsOn(RepositoryName repository) => Subject.IsOn(repository);

    /// <summary>Whether this pull request proposes it.</summary>
    public bool IsProposedBy(PullRequestKey pullRequest) => Subject.Key() == pullRequest;

    /// <summary>The prints of the shapes it compared.</summary>
    public ComparisonPrint Print() => Outcome.Print();

    /// <summary>Whether it compared the shapes of these prints: then nothing is computed again.</summary>
    public bool HasCompared(ComparisonPrint print) => Outcome.Print() == print;

    /// <summary>Whether the shape in force is the one it compared.</summary>
    public bool HasComparedInForce(OperationsPrint print) => Outcome.HasComparedInForce(print);

    /// <summary>Whether its pull request is still at this head and the shape in force of its API is the one it compared.</summary>
    internal bool IsUnchanged(CommitId head, Func<ApiName, OperationsPrint?> inForce) =>
        Subject.IsAt(head) && inForce(Api()) is { } print && HasComparedInForce(print);

    /// <summary>What the end of its pull request makes of it (Q2); kept as it is once already merged, its end not asked.</summary>
    internal VersionComparison? EndedBy(Func<PullRequestKey, PullRequestEnd> endOf) => IsMerged() ? this : endOf(PullRequest()).Of(this);

    /// <summary>The same comparison, with its date, its pull request read at this head.</summary>
    public VersionComparison MovedTo(PullRequestHead head) => this with { Subject = Subject.MovedTo(head) };

    /// <summary>The same comparison, kept once its pull request merged on this date (Q2).</summary>
    public VersionComparison MergedOn(DateTimeOffset mergedAt) =>
        this with { Outcome = Outcome.MergedOn(mergedAt) };

    /// <summary>
    /// Whether a comparison of the same API made after this one takes its place: the next version. The same version written again ends no
    /// change of version, whose calendar stays open (FR-305).
    /// </summary>
    internal bool IsFollowedBy(VersionComparison other) =>
        other.Api() == Api() && other.ComparedAt() > ComparedAt() && (KeepsItsVersion() || !other.KeepsItsVersion());

    /// <summary>The two versions it compared.</summary>
    public ComparedVersions Versions() => Outcome.Versions();

    /// <summary>Whether at least one of its changes breaks a consumer: the card of its API says « changement cassant » (EP-001-S21).</summary>
    public bool Breaks() => Outcome.Findings.Operations.Breaking() > 0;

    /// <summary>
    /// The change that says in one sentence what it changes (EP-001-S21, Q1): its first breaking change, as
    /// <c>diff.classifier v1</c> ordered them, otherwise its first change; none when it found no change.
    /// </summary>
    public NamedChange? Headline() => BreakingChanges().Concat(Changes()).FirstOrDefault();

    /// <summary>How many changes it found, every operation together.</summary>
    public int ChangeCount() => Changes().Count();

    /// <summary>Its changes, operation by operation, in the order of its changes.</summary>
    private IEnumerable<NamedChange> Changes() =>
        Outcome.Findings.Operations.SelectMany(operation => operation.Changes.Select(change => new NamedChange(operation.Name, change)));

    /// <summary>Whether the version it proposes removes this field of this operation.</summary>
    internal bool Removes(OperationKey operation, FieldSpot field) => Changes().Any(change => change.Key() == operation && change.Change.Removes(field));

    /// <summary>
    /// Whether the partners read of it (FR-609): while it is only proposed; once merged, as long as the version it breaks is
    /// served as far as Foundry knows, the announced day included. Without an announced date nothing tells that it no longer is,
    /// whatever version came into force since.
    /// </summary>
    internal bool IsTold(DateOnly? servedUntil, DateOnly today) => !IsMerged() || servedUntil is not { } last || today <= last;

    /// <summary>Its changes that break a consumer, operation by operation, in the order of its changes.</summary>
    internal IEnumerable<NamedChange> BreakingChanges() => Outcome.BreakingChanges();

    /// <summary>What identifies it for a migration guide: its API, its pull request and the digest of the shape proposed.</summary>
    internal IEnumerable<string> Fingerprint() => [.. Subject.Fingerprint(), Outcome.ProposedDigest()];

    /// <summary>The pull request that proposes it.</summary>
    public PullRequestKey PullRequest() => Subject.Key();

    private ComparisonState State() => Outcome.State();

    private int CompareWith(VersionComparison other)
    {
        var recency = other.ComparedAt().CompareTo(ComparedAt());
        return recency != 0 ? recency : Subject.CompareWith(other.Subject);
    }
}
