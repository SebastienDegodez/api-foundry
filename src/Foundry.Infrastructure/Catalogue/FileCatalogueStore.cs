using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The catalogue kept as files in the directory shared by the replicas (<c>foundry.decisions.directory</c>), under
/// <c>.catalogue/</c>, which no team space can be named (a team space never starts with <c>.</c>): the internal view in
/// <c>internal.json</c>, written beside then moved in place, so that a reader sees the former or the next document whole
/// and a crash while writing keeps the former. A document it cannot read (written by a later version) counts as no
/// catalogue and is reported to <c>skipped</c>: the next pass writes it again. The document read stays in memory, so that a
/// reading of 500 APIs answers under 300 ms at the 95th percentile (NFR-03), with the fingerprint of its file (last write
/// and length) and for <see cref="KeptAtMost"/> at most: a reading only looks at the file and reads it again once its
/// fingerprint changes; a pass of another replica the fingerprint cannot tell apart (the same length written within the
/// same tick of a coarse clock, or attributes a network file system caches) is read at the latest once the copy is that
/// old. Concurrent readings share the copy in memory without the lock of the process, which only a reading of the file
/// takes, once for all the readings waiting on it; a document it cannot read is never kept.
/// </summary>
internal sealed class FileCatalogueStore : ICatalogueStoreGateway
{
    /// <summary>The folder of the catalogue in the shared directory.</summary>
    internal const string Folder = ".catalogue";

    /// <summary>How long the document read stays in memory at most before the file is read again.</summary>
    internal static readonly TimeSpan KeptAtMost = TimeSpan.FromSeconds(5);

    private const string FileName = "internal.json";

    private readonly string file;
    private readonly Action<string> skipped;
    private readonly TimeProvider clock;
    private volatile KeptDocument? kept;

    /// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    /// <param name="clock">Measures how long the document read has been kept; the clock of the system by default.</param>
    public FileCatalogueStore(string directory, Action<string>? skipped = null, TimeProvider? clock = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        file = Path.Combine(Path.GetFullPath(directory), Folder, FileName);
        this.skipped = skipped ?? StoreFiles.Warn;
        this.clock = clock ?? TimeProvider.System;
    }

    /// <summary>
    /// Replaces the internal view with the one this pass read: the same document under the same gate of the process, which
    /// is awaited rather than blocked on, and written with the asynchronous streams.
    /// </summary>
    public async Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await StoreFiles.ReplaceAsync(file, JsonSerializer.SerializeToUtf8Bytes(StoredCatalogue.Of(catalogue), StoredCatalogueJson.Default.StoredCatalogue), cancellationToken);
            kept = null;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The internal view of the last pass: the copy in memory while it is current, the file read without blocking otherwise; none before the first pass.</summary>
    public async Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken)
    {
        StoreFiles.RefuseLinks(file);
        return Kept() ?? await ReadAgainAsync(cancellationToken);
    }

    /// <summary>The copy in memory while it is that of the file and younger than <see cref="KeptAtMost"/>; none otherwise.</summary>
    private InternalCatalogue? Kept()
    {
        var known = kept;
        return known is not null && clock.GetElapsedTime(known.ReadAt) < KeptAtMost && known.Fingerprint == DocumentFingerprint.Of(file)
            ? known.Catalogue
            : null;
    }

    /// <summary>
    /// Reads the file under the lock of the process, awaited rather than blocked on, unless a reading that held the lock
    /// meanwhile kept it, and keeps what it read when it could read it.
    /// </summary>
    private async Task<InternalCatalogue?> ReadAgainAsync(CancellationToken cancellationToken)
    {
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            return Kept() ?? await ReadAndKeepAsync(cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<InternalCatalogue?> ReadAndKeepAsync(CancellationToken cancellationToken)
    {
        var readAt = clock.GetTimestamp();
        var fingerprint = DocumentFingerprint.Of(file);
        var catalogue = fingerprint is null ? null : await ParsedAsync(file, cancellationToken);
        kept = fingerprint is not null && catalogue is not null ? new KeptDocument(fingerprint, catalogue, readAt) : null;
        return catalogue;
    }

    /// <summary>
    /// The document, read without blocking. A cancellation is not an unreadable document: it goes up to the caller.
    /// </summary>
    private async Task<InternalCatalogue?> ParsedAsync(string document, CancellationToken cancellationToken)
    {
        try
        {
            return JsonSerializer.Deserialize(await File.ReadAllBytesAsync(document, cancellationToken), StoredCatalogueJson.Default.StoredCatalogue)?.Catalogue();
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable) && unreadable is not OperationCanceledException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable catalogue {document}: {unreadable.Message}");
            return null;
        }
    }
}

/// <summary>What tells two versions of the document apart: the last write of its file, in UTC, and its length.</summary>
internal sealed record DocumentFingerprint(DateTime LastWriteUtc, long Length)
{
    /// <summary>The fingerprint of the file; none when there is no file.</summary>
    internal static DocumentFingerprint? Of(string file)
    {
        var document = new FileInfo(file);
        return document.Exists ? new DocumentFingerprint(document.LastWriteTimeUtc, document.Length) : null;
    }
}

/// <summary>The catalogue read, with the fingerprint of the file it was read from and when it was read (a timestamp of the clock).</summary>
internal sealed record KeptDocument(DocumentFingerprint Fingerprint, InternalCatalogue Catalogue, long ReadAt);

/// <summary>
/// The internal view of the catalogue as a file. Additions only: a document without comparisons has none, a document without
/// replays (written before them, EP-003-S03) has none, a document without availabilities (written before them, EP-003-S10)
/// has none, a document without calls of each version (written before them, EP-003-S11) has none, a document without the
/// versions seen in force (written before them, FR-405) has none, a document without the comparisons replaced (written before
/// them, FR-609) has none.
/// </summary>
internal sealed record StoredCatalogue(
    string ProjectedAt,
    List<StoredCatalogueApi> Apis,
    List<StoredComparison>? Comparisons = null,
    List<StoredReplay>? Replays = null,
    List<StoredAvailability>? Availabilities = null,
    StoredVersionCalls? Calls = null,
    List<StoredVersion>? InForce = null,
    List<StoredVersion>? OnlyProposed = null)
{
    /// <summary>The merged comparisons a more recent one replaced, which the partners still read of (FR-609), as does an agent that asks what changed since a version (FR-301); absent without any, and in a document written before they were kept.</summary>
    public List<StoredComparison>? Replaced { get; init; }

    internal static StoredCatalogue Of(InternalCatalogue catalogue) =>
        new(StoreFiles.InstantText(catalogue.ProjectedAt), [.. catalogue.Entries.Select(entry => StoredCatalogueApi.Of(entry, catalogue.Entries))],
            [.. catalogue.Comparisons.Select(StoredComparison.Of)], catalogue.Replays.Any() ? [.. catalogue.Replays.Select(StoredReplay.Of)] : null,
            catalogue.Availabilities.Any() ? [.. catalogue.Availabilities.Select(StoredAvailability.Of)] : null,
            StoredVersionCalls.Of(catalogue.VersionCalls),
            catalogue.InForce.Any() ? [.. catalogue.InForce.Select(StoredVersion.Of)] : null,
            catalogue.InForce.OnlyProposed.Count == 0 ? null : [.. catalogue.InForce.OnlyProposed.Select(StoredVersion.Of)])
        {
            Replaced = catalogue.Comparisons.Replaced.Count == 0 ? null : [.. catalogue.Comparisons.Replaced.Select(StoredComparison.Of)],
        };

    /// <summary>The document of the catalogue, as a row of a database keeps it: typed, as Dapper.AOT does not see the JSON source generator's types.</summary>
    internal static string TextOf(InternalCatalogue catalogue) => JsonSerializer.Serialize(Of(catalogue), StoredCatalogueJson.Default.StoredCatalogue);

    /// <summary>The catalogue a document keeps; it throws when the document cannot be read.</summary>
    internal static InternalCatalogue? CatalogueOf(string document) => JsonSerializer.Deserialize(document, StoredCatalogueJson.Default.StoredCatalogue)?.Catalogue();

    internal InternalCatalogue Catalogue() => InternalCatalogue.Of(
        CatalogueEntries.Of(Apis.Select(api => api.Entry()), Apis.Where(api => api.FirstVersion).Select(api => new ApiName(api.Name))),
        new CataloguePass(new CatalogueTimeline(
            StoreFiles.Instant(ProjectedAt),
            VersionsInForce.Of((InForce ?? []).Select(version => version.Version()), (OnlyProposed ?? []).Select(version => version.Version()))), new ProposedVersions(
            VersionComparisons.Of((Comparisons ?? []).Select(comparison => comparison.Comparison())).Replacing((Replaced ?? []).Select(comparison => comparison.Comparison())),
            new ProposedFollowUps(
                VersionReplays.Of((Replays ?? []).Select(replay => replay.Replay(Comparisons ?? []))),
                new CalendarFacts(
                    MockAvailabilities.Of((Availabilities ?? []).Select(availability => availability.Availability())),
                    Calls?.VersionCalls() ?? VersionCalls.None)))));
}

/// <summary>A version of an API a pass saw in force, or set apart as only proposed (FR-405).</summary>
internal sealed record StoredVersion(string Api, string Number)
{
    internal static StoredVersion Of(ApiIdentity version) => new(version.Name.Value, version.Version.Value);

    internal ApiIdentity Version() => ApiIdentity.Of(Api, Number);
}

/// <summary>
/// One API of the catalogue: its owner's knowledge as a constant name (<c>KNOWN</c>, <c>UNKNOWN</c>), a known owner of no
/// team being common; its import date in ISO-8601, UTC, absent when Microcks gave none; whether it is the first version of
/// its name, false when absent; the state of its audit, absent while it was never audited and in a document written before
/// the audit at the pass (EP-001-S03); for an API without contract, its proposed contract, absent for an API with a
/// contract and in a document written before the APIs without contract (EP-001-S15); its contract / traffic divergences,
/// absent when no traffic was observed and in a document written before they were counted at the pass (EP-001-S10); its
/// delivered examples, absent when there is none and in a document written before they were kept (EP-001-S07).
/// </summary>
internal sealed record StoredCatalogueApi(
    string Name,
    string Version,
    string Protocol,
    StoredOwner Owner,
    string? ImportedAt = null,
    bool FirstVersion = false,
    StoredAudit? Audit = null,
    StoredProposal? Proposal = null,
    StoredDivergences? Divergences = null,
    List<StoredExample>? Examples = null)
{
    internal static StoredCatalogueApi Of(CatalogueEntry entry, CatalogueEntries entries) => new(
        entry.Api.Identity.Name.Value, entry.Api.Identity.Version.Value, entry.Api.Protocol.Name, StoredOwner.Of(entry.Import.Owner),
        entry.Import.Date.At is { } importedAt ? StoreFiles.InstantText(importedAt) : null, entries.IsFirstVersion(entry.Api.Identity.Name),
        StoredAudit.Of(entry.Audit), entry.Proposal is { } proposal ? StoredProposal.Of(proposal) : null, StoredDivergences.Of(entry.Divergences),
        entry.Examples.All.Count == 0 ? null : [.. entry.Examples.All.Select(StoredExample.Of)])
    {
        Repository = entry.Import.Repository is { } repository ? StoredRepository.Of(repository) : null,
        Importers = entry.Import.Origin.Importers is { } importers ? StoredImporters.Of(importers) : null,
        ExamplesReadInPart = entry.Examples.ReadWhole ? null : true,
        TrafficReadInPart = entry.Divergences.Reading.Whole ? null : true,
    };

    /// <summary>
    /// The bound repository that carries its contract, with its forge (EP-001-S23); absent when its importer reads none, and
    /// in a document written before it was kept.
    /// </summary>
    public StoredRepository? Repository { get; init; }

    /// <summary>The repositories of its importers (A2.8); absent for an API without contract, and in a document written before they were kept.</summary>
    public StoredImporters? Importers { get; init; }

    /// <summary>Whether a delivery of an example could not be read; absent when every one was, and in a document written before it was told.</summary>
    public bool? ExamplesReadInPart { get; init; }

    /// <summary>Whether a count or a decision of a team on the traffic could not be read; absent when every one was, and in a document written before it was told.</summary>
    public bool? TrafficReadInPart { get; init; }

    internal CatalogueEntry Entry() => new(
        new ServedApi(ApiIdentity.Of(Name, Version), new ApiProtocol(Protocol)),
        new ApiFacts(
            new ApiImport(
                Owner.Owner(),
                new ImportOrigin(
                    new ImportDate(ImportedAt is { } importedAt ? StoreFiles.Instant(importedAt) : null),
                    new ImportRepositories(Repository?.Named(), Importers?.Repositories()))),
            new ApiFindings(
                new ContractStanding(Audit?.Audit() ?? CatalogueAudit.None, Proposal?.Proposal()),
                new ApiEvidence(TrafficReadInPart is true ? Observed().ReadInPart() : Observed(), Domain.Catalogue.ApiExamples.Of((Examples ?? []).Select(example => example.Delivered())) with { ReadWhole = ExamplesReadInPart is not true }))));

    private TrafficDivergences Observed() => Divergences?.Divergences() ?? TrafficDivergences.NotObserved;
}

/// <summary>
/// An example a merged pull request delivered for an API (EP-001-S07): its operation and name, its technique, the kinds of
/// origin of its values, when its pull request merged in ISO-8601, UTC, the status of its response, absent when not known,
/// and the person who reviewed it and when, both absent when the team's rule accepted it (the date absent too for a line of
/// the journal written before it was kept), and its last test in Microcks, absent when no test replayed it (EP-001-S13).
/// Names, codes and dates only (NFR-02).
/// </summary>
internal sealed record StoredExample(
    string Operation,
    string Example,
    string Technique,
    List<string> Origins,
    string DeliveredAt,
    string? Status = null,
    string? ReviewedBy = null,
    string? ReviewedAt = null,
    StoredLastTest? LastTest = null)
{
    /// <summary>Whether no other merged pull request delivered it; absent when one did, and in a document written before it was kept.</summary>
    public bool? DeliveredOnce { get; init; }

    internal static StoredExample Of(DeliveredApiExample delivered)
    {
        var (making, endorsement) = (delivered.Trace.Making, delivered.Trace.Endorsement);
        return new(
            delivered.Example.Operation.Value, delivered.Example.Name, making.Answer.Technique, [.. making.Origins],
            StoreFiles.InstantText(endorsement.DeliveredAt), making.Answer.Status, endorsement.Reviewer?.Name,
            endorsement.Reviewer?.At is { } reviewedAt ? StoreFiles.InstantText(reviewedAt) : null,
            delivered.Trace.Replay is { } replay ? StoredLastTest.Of(replay) : null)
        {
            DeliveredOnce = endorsement.Delivery.Once ? true : null,
        };
    }

    internal DeliveredApiExample Delivered() => new(
        new ExampleOfOperation(new OperationKey(Operation), Example),
        new ExampleTrace(
            new ExampleMaking(new ExampleAnswer(Technique, Status), [.. Origins]),
            new ExampleProof(
                new ExampleEndorsement(
                    ReviewedBy is { } name ? new ExampleReviewer(name, ReviewedAt is { } reviewedAt ? StoreFiles.Instant(reviewedAt) : null) : null,
                    new ExampleDelivery(StoreFiles.Instant(DeliveredAt), DeliveredOnce is true)),
                LastTest?.Replay())));
}

/// <summary>
/// The last test of Microcks that replayed an example (EP-001-S13): its outcome (<c>passed</c>, <c>failed</c>) and when it
/// was launched, in ISO-8601, UTC. An outcome no version of Foundry writes reads as no last test.
/// </summary>
internal sealed record StoredLastTest(string Outcome, string At)
{
    internal static StoredLastTest Of(ExampleReplay replay) => new(replay.OutcomeText(), StoreFiles.InstantText(replay.At));

    internal ExampleReplay? Replay() => ExampleReplay.Of(Outcome, StoreFiles.Instant(At));
}

/// <summary>
/// The contract / traffic divergences of an API: breaking, non-breaking, how many of them its team accepted, and when they
/// were checked in ISO-8601, UTC; none when no traffic was observed. With them, the divergences no team accepted, each
/// dated by the hour the pass first saw it (EP-001-S21), absent when there is none and in a document written before they
/// were kept.
/// </summary>
internal sealed record StoredDivergences(int Breaking, int NonBreaking, int Accepted, string CheckedAt, List<StoredOperationDivergences>? Operations = null, List<StoredSeenDivergence>? Seen = null)
{
    internal static StoredDivergences? Of(TrafficDivergences divergences) => divergences.Check is { } check
        ? new(check.Counts.Breaking, check.Counts.NonBreaking, check.Counts.Accepted, StoreFiles.InstantText(check.CheckedAt),
            divergences.Operations.Any() ? [.. divergences.Operations.Select(StoredOperationDivergences.Of)] : null,
            divergences.Seen.Any() ? [.. divergences.Seen.Select(StoredSeenDivergence.Of)] : null)
        : null;

    /// <summary>The divergences, those of each operation and those no team accepted; none of either for a document written before they were kept (EP-001-S24, EP-001-S21).</summary>
    internal TrafficDivergences Divergences() =>
        TrafficDivergences.Of(
            new DivergenceCounts(Breaking, NonBreaking, Accepted),
            StoreFiles.Instant(CheckedAt),
            OperationDivergences.Of((Operations ?? []).Select(operation => operation.Divergence())))
            .Seeing(SeenDivergences.Of((Seen ?? []).Select(seen => seen.Seen())));
}

/// <summary>The contract / traffic divergences of one operation: its key, breaking, non-breaking, and how many of them were accepted (EP-001-S24).</summary>
internal sealed record StoredOperationDivergences(string Operation, int Breaking, int NonBreaking, int Accepted)
{
    internal static StoredOperationDivergences Of(OperationDivergence divergence) =>
        new(divergence.Operation.Value, divergence.Counts.Breaking, divergence.Counts.NonBreaking, divergence.Counts.Accepted);

    internal OperationDivergence Divergence() => new(new OperationKey(Operation), new DivergenceCounts(Breaking, NonBreaking, Accepted));
}

/// <summary>
/// A divergence of an API no team accepted (EP-001-S21): its operation, the rule that found it, the part of the call and the
/// field, empty for a status, and when the pass first saw it in ISO-8601, UTC. Names only, never a value (NFR-02).
/// </summary>
internal sealed record StoredSeenDivergence(string Operation, string Rule, string Part, string Field, string SeenAt)
{
    internal static StoredSeenDivergence Of(SeenDivergence seen)
    {
        var ((operation, (rule, (part, field))), at) = seen;
        return new(operation.Value, rule, part, field, StoreFiles.InstantText(at));
    }

    internal SeenDivergence Seen() =>
        new(new DivergenceSighting(new OperationKey(Operation), new DivergenceFinding(Rule, new DivergenceSite(Part, Field))), StoreFiles.Instant(SeenAt));
}

/// <summary>
/// The proposed contract of an API without contract: the state of its review as a constant name (<c>IN_REVIEW</c>,
/// <c>ACCEPTED</c>, <c>REJECTED</c>), its dates in ISO-8601, UTC, the decision absent while in review, and its shape; never
/// the reason of a decision nor who decided.
/// </summary>
internal sealed record StoredProposal(string State, string ProposedAt, List<StoredShapeOperation> Operations, string? DecidedAt = null)
{
    internal static StoredProposal Of(ContractProposal proposal) => new(
        StoreFiles.ConstantName(ConstantOf(proposal.Review.State)), StoreFiles.InstantText(proposal.Review.Dates.ProposedAt),
        [.. proposal.Shape.Select(StoredShapeOperation.Of)],
        proposal.Review.Dates.DecidedAt is { } decidedAt ? StoreFiles.InstantText(decidedAt) : null);

    internal ContractProposal Proposal() => new(
        new ProposalReview(
            StoreFiles.Named(State, Enum.GetValues<ProposalReviewState>(), ConstantOf),
            new ReviewDates(StoreFiles.Instant(ProposedAt), DecidedAt is { } decidedAt ? StoreFiles.Instant(decidedAt) : null)),
        new ProposedShape([.. Operations.Select(operation => operation.Operation())]));

    /// <summary><c>InReview</c> as <c>in-review</c>, so that its constant name reads <c>IN_REVIEW</c>.</summary>
    private static string ConstantOf(ProposalReviewState state) => state == ProposalReviewState.InReview ? "in-review" : state.ToString();
}

/// <summary>One operation of a proposed contract: its method, its path and its fields.</summary>
internal sealed record StoredShapeOperation(string Method, string Path, List<StoredShapeField> Fields)
{
    internal static StoredShapeOperation Of(ShapeOperation operation) =>
        new(operation.Route.Method, operation.Route.Path, [.. operation.Fields.Select(StoredShapeField.Of)]);

    internal ShapeOperation Operation() => new(new ShapeRoute(Method, Path), [.. Fields.Select(field => field.Field())]);
}

/// <summary>One field of an operation of a proposed contract: its place, its path, whether it is required and its types.</summary>
internal sealed record StoredShapeField(string Place, string Path, bool Required, List<string> Types)
{
    internal static StoredShapeField Of(ShapeField field) => new(field.Spot.Place, field.Spot.Path, field.Kind.Required, [.. field.Kind.Types]);

    internal ShapeField Field() => new(new FieldSpot(Place, Path), new FieldKind(Required, [.. Types]));
}

/// <summary>
/// The state of the audit of an API: its last successful audit, the summary only, and the date of its last failed audit
/// in ISO-8601, UTC, each absent until there is one; none while never audited.
/// </summary>
internal sealed record StoredAudit(StoredSummary? Summary = null, string? FailedAt = null)
{
    internal static StoredAudit? Of(CatalogueAudit audit) => audit == CatalogueAudit.None
        ? null
        : new(audit.Success is { } success ? StoredSummary.Of(success) : null, audit.FailedAt() is { } failedAt ? StoreFiles.InstantText(failedAt) : null);

    internal CatalogueAudit Audit() =>
        new(Summary?.Audit(), FailedAt is { } failedAt ? new AuditFailure(StoreFiles.Instant(failedAt)) : null);
}

/// <summary>The last successful audit of an API: the print of the contract it read, its errors and warnings, its date in ISO-8601, UTC.</summary>
internal sealed record StoredSummary(string Print, int Errors, int Warnings, string AuditedAt)
{
    internal static StoredSummary Of(SuccessfulAudit audit) => new(
        audit.Print.Digest, audit.Summary.Counts.Errors, audit.Summary.Counts.Warnings, StoreFiles.InstantText(audit.Summary.AuditedAt));

    internal SuccessfulAudit Audit() =>
        new(new AuditedPrint(Print), new AuditSummary(new FindingCounts(Errors, Warnings), StoreFiles.Instant(AuditedAt)));
}

/// <summary>The owner of an API of the catalogue: whether Foundry knows it, and its teams.</summary>
internal sealed record StoredOwner(string Knowledge, List<string> Teams)
{
    internal static StoredOwner Of(ApiOwner owner) =>
        new(StoreFiles.ConstantName(owner.Knowledge.ToString()), [.. owner.Teams.Select(team => team.Value)]);

    internal ApiOwner Owner() => new(Teams.Select(team => new TeamSpaceId(team)), KnowledgeOf(Knowledge));

    // Stryker disable once String : exception message, the document is skipped and the text only goes to the log
    private static OwnerKnowledge KnowledgeOf(string name) =>
        Enum.GetValues<OwnerKnowledge>().Where(knowledge => StoreFiles.ConstantName(knowledge.ToString()) == name).Select(knowledge => (OwnerKnowledge?)knowledge).FirstOrDefault()
        ?? throw new FormatException("Unknown owner knowledge: " + name);
}

/// <summary>The repositories the importers of an API read, and those they lost their link to.</summary>
internal sealed record StoredImporters(List<StoredRepository> Read, List<StoredRepository>? Unlinked = null)
{
    internal static StoredImporters Of(ImportingRepositories importers) => new(
        [.. importers.Read.Select(StoredRepository.Of)], importers.Unlinked.Count == 0 ? null : [.. importers.Unlinked.Select(StoredRepository.Of)]);

    internal ImportingRepositories Repositories() => new(
        new ValueList<RepositoryName>(Read.Select(repository => repository.Named())), new ValueList<RepositoryName>((Unlinked ?? []).Select(repository => repository.Named())));
}

/// <summary>A repository as the catalogue keeps it: its forge, by its identifier, and its name (EP-001-S23).</summary>
internal sealed record StoredRepository(string Forge, string Name)
{
    internal static StoredRepository Of(RepositoryName repository) => new(repository.Forge.Identifier, repository.Value);

    internal RepositoryName Named() => new(Foundry.Domain.SharedKernel.Forge.Named(Forge), Name);
}

/// <summary>
/// A comparison of a version proposed before its merge (FR-301): the API, the pull request that proposes it (its
/// repository with its forge, number, address and head commit), the two versions and the prints of their shapes, the date
/// of the comparison and of the merge (absent while proposed), whether the classification was unavailable, and the changes
/// by operation as <c>diff.classifier v1</c> gave them; what it did not compare, and how many such places are not named, absent when it
/// compared everything; the name of the API in the version proposed, absent when it is that of the API; the other service the pull request touches, absent when none.
/// </summary>
internal sealed record StoredComparison(
    string Api,
    string Forge,
    string Repository,
    int Number,
    string Address,
    string Head,
    string CurrentVersion,
    string ProposedVersion,
    string CurrentPrint,
    string ProposedPrint,
    string ComparedAt,
    bool Unavailable,
    List<StoredOperationChanges> Operations,
    string? MergedAt = null,
    List<StoredUncomparedPlace>? NotCompared = null,
    int? OthersNotCompared = null,
    string? ProposedApi = null,
    string? LeftAside = null)
{
    internal static StoredComparison Of(VersionComparison comparison)
    {
        var (subject, outcome) = comparison;
        var (key, head) = subject.PullRequest;
        var state = outcome.Findings.State;
        return new(
            subject.Api.Value, key.Repository.Forge.Identifier, key.Repository.Value, key.Number.Value, head.Address.AbsoluteUri, head.Commit.Text,
            outcome.Basis.Versions.Current.Value, outcome.Basis.Versions.Proposed.Value, outcome.Basis.Print.Current.Digest, outcome.Basis.Print.Proposed.Digest,
            StoreFiles.InstantText(state.ComparedAt), outcome.Findings.Operations.Unavailable,
            [.. outcome.Findings.Operations.Select(StoredOperationChanges.Of)],
            state.MergedAt is { } mergedAt ? StoreFiles.InstantText(mergedAt) : null,
            outcome.Findings.Operations.NotCompared.AreNone() ? null : [.. outcome.Findings.Operations.NotCompared.Named.Select(StoredUncomparedPlace.Of)],
            outcome.Findings.Operations.NotCompared.Others is > 0 and var others ? others : null,
            outcome.Basis.Versions.ProposedAs?.Value,
            outcome.Basis.Versions.LeftAside?.Value);
    }

    internal VersionComparison Comparison() => new(
        new ComparisonSubject(new ApiName(Api), new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Foundry.Domain.SharedKernel.Forge.Named(Forge), Repository), new PullRequestNumber(Number)),
            new PullRequestHead(new Uri(Address), new CommitId(Head)))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion(CurrentVersion), new ApiVersion(ProposedVersion)) { ProposedAs = Named(ProposedApi), LeftAside = Named(LeftAside) }, new ComparisonPrint(new OperationsPrint(CurrentPrint), new OperationsPrint(ProposedPrint))),
            new ComparisonFindings(
                new ComparisonState(StoreFiles.Instant(ComparedAt), MergedAt is { } mergedAt ? StoreFiles.Instant(mergedAt) : null),
                Unavailable ? ChangedOperations.Unclassified : ChangedOperations.Of(Operations.Select(operation => operation.Operation()))
                    .Beside(new UncomparedPlaces([.. (NotCompared ?? []).Select(place => place.Place())], OthersNotCompared ?? 0)))));

    private static ApiName? Named(string? name) => name is null ? null : new ApiName(name);
}

/// <summary>A place a comparison did not compare: its operation, its part, its location, why, and the language or the reference that explains it.</summary>
internal sealed record StoredUncomparedPlace(string Key, string Part, List<string> Location, string Kind, string Value)
{
    internal static StoredUncomparedPlace Of(UncomparedPlace place) => new(
        place.Operation.Value, place.Site.Place.Part.Text, [.. place.Site.Place.Location], place.Site.Facet.Kind.Text, place.Site.Facet.Value.Text);

    internal UncomparedPlace Place() => new(new OperationKey(Key), new ChangeSite(
        new ChangePlace(new MessagePart(Part), [.. Location]), new ChangeFacet(new ChangeKind(Kind), new ChangeValue(Value))));
}

/// <summary>
/// The changes of one operation: its verb and path, its <c>operationId</c> when a contract gives one, and each change; the other names of
/// the same side of a channel, absent when it has none.
/// </summary>
internal sealed record StoredOperationChanges(string Key, List<StoredChange> Changes, string? Identifier = null, List<string>? Others = null)
{
    internal static StoredOperationChanges Of(ChangedOperation operation) =>
        new(operation.Name.Key.Value, [.. operation.Changes.Select(StoredChange.Of)], operation.Name.Identifier?.Text,
            operation.Name.Identifier is { Others.Count: > 0 } identifier ? [.. identifier.Others] : null);

    internal ChangedOperation Operation() =>
        new(new OperationName(new OperationKey(Key), Identifier is null ? null : new OperationId(Identifier) { Others = [.. Others ?? []] }), new OperationChanges(Changes.Select(change => change.Change())));
}

/// <summary>One change as <c>diff.classifier v1</c> gave it.</summary>
internal sealed record StoredChange(string Part, List<string> Location, string Kind, string Value, string Sign, string Verdict)
{
    internal static StoredChange Of(OperationChange change) => new(
        change.Site.Place.Part.Text, [.. change.Site.Place.Location], change.Site.Facet.Kind.Text, change.Site.Facet.Value.Text,
        change.Judgement.Sign.Text, change.Judgement.Verdict.Text);

    internal OperationChange Change() =>
        new(new ChangeSite(new ChangePlace(new MessagePart(Part), [.. Location]), new ChangeFacet(new ChangeKind(Kind), new ChangeValue(Value))),
            new ChangeJudgement(new ChangeSign(Sign), new ChangeVerdict(Verdict)));
}

/// <summary>
/// The replay of a version proposed (FR-302): the API and the version it replays, the prints of the shapes the comparison of
/// that version compared when it last wrote its examples (Q2), the address of its pull request and when it was opened, the
/// examples it writes by operation and name, how many verified examples it left out because the version removes their
/// operation (Q1), and since when they are available on the mock, absent while they are not; its last replay test, absent
/// while none was read; the version in force its examples come from, which names that test, absent from a document written
/// before it was kept (Q4). Names only (NFR-02).
/// </summary>
internal sealed record StoredReplay(
    string Api,
    string Version,
    string CurrentPrint,
    string ProposedPrint,
    string Address,
    string OpenedAt,
    List<StoredReplayedExample> Examples,
    int Withdrawn,
    string? ImportedAt = null,
    StoredSampledTraffic? Traffic = null,
    StoredReplayTest? Test = null,
    string? InForce = null)
{
    internal static StoredReplay Of(VersionReplay replay) => new(
        replay.Replayed.Name.Value, replay.Replayed.Version.Value, replay.Proposal.Print.Current.Digest, replay.Proposal.Print.Proposed.Digest,
        replay.Opening.Address.AbsoluteUri, StoreFiles.InstantText(replay.Opening.OpenedAt),
        [.. replay.Selection.Examples.Select(example => new StoredReplayedExample(example.Operation.Value, example.Name))], replay.Selection.Withdrawn,
        replay.ImportedAt is { } importedAt ? StoreFiles.InstantText(importedAt) : null,
        StoredSampledTraffic.Of(replay.Selection.Traffic),
        replay.Test is { } test ? StoredReplayTest.Of(test) : null,
        replay.Proposal.InForce.Value);

    /// <summary>
    /// The replay this document keeps; written before the version in force was kept on it, that version is the one in force
    /// its comparison, <paramref name="comparisons"/>, compared, and unknown without one: its own version, so no test is read.
    /// </summary>
    internal VersionReplay Replay(IEnumerable<StoredComparison> comparisons) => new(
        new ReplayedProposal(ApiIdentity.Of(Api, Version), new ComparisonBasis(
            new ComparedVersions(new ApiVersion(InForce ?? InForceOf(comparisons)), new ApiVersion(Version)),
            new ComparisonPrint(new OperationsPrint(CurrentPrint), new OperationsPrint(ProposedPrint)))),
        new ReplayProgress(
            new ReplayOpening(new Uri(Address), StoreFiles.Instant(OpenedAt)),
            new ReplayImport(
                new ReplaySelection([.. Examples.Select(example => new ExampleOfOperation(new OperationKey(example.Operation), example.Example))], Withdrawn)
                {
                    Traffic = Traffic?.Sampled() ?? SampledTraffic.None,
                },
                new ReplayOnMock(ImportedAt is { } importedAt ? StoreFiles.Instant(importedAt) : null, Test?.Tested()))));

    private string InForceOf(IEnumerable<StoredComparison> comparisons) =>
        comparisons.FirstOrDefault(comparison => comparison.Api == Api && comparison.ProposedVersion == Version)?.CurrentVersion ?? Version;
}

/// <summary>
/// The last replay test the team's CI launched against the mock of the version replayed (EP-003-S05): when it was
/// launched, in ISO-8601, UTC, and per operation the examples replayed and failing, the samples replayed and refused and
/// the calls the refused ones represent; absent while none was read. Counts only (NFR-02).
/// </summary>
internal sealed record StoredReplayTest(string TestedAt, List<StoredReplayedOperation> Operations)
{
    internal static StoredReplayTest Of(ReplayTest test) => new(StoreFiles.InstantText(test.TestedAt), [.. test.Operations.Select(StoredReplayedOperation.Of)]);

    internal ReplayTest Tested() => new(StoreFiles.Instant(TestedAt), Operations.Select(operation => operation.Replayed()).ToValueList());
}

/// <summary>What a replay test found for an operation (<c>POST /refunds</c>), counts only.</summary>
internal sealed record StoredReplayedOperation(string Operation, int Examples, int FailedExamples, int Samples, int RefusedSamples, long RefusedCalls)
{
    internal static StoredReplayedOperation Of(ReplayedOperation replayed)
    {
        var (operation, ((examples, failed), ((samples, refused), calls))) = replayed;
        return new(operation.Value, examples, failed, samples, refused, calls);
    }

    internal ReplayedOperation Replayed() =>
        new(new OperationKey(Operation), new OperationReplay(new ReplayTally(Examples, FailedExamples), new SampleTally(new ReplayTally(Samples, RefusedSamples), RefusedCalls)));
}

/// <summary>
/// The traffic samples a replay writes (EP-003-S04): when they were taken, in ISO-8601, UTC, and for each operation
/// touched the names of its samples and the calls they represent; absent from a replay that took none, or
/// written before them. Names and numbers only (NFR-02).
/// </summary>
internal sealed record StoredSampledTraffic(string SampledAt, List<StoredSampledOperation> Operations)
{
    internal static StoredSampledTraffic? Of(SampledTraffic traffic) => traffic.SampledAt is { } at
        ? new(StoreFiles.InstantText(at), [.. traffic.Operations.Select(operation =>
            new StoredSampledOperation(operation.Operation.Value, [.. operation.Sampled.Names], operation.Sampled.Calls))])
        : null;

    internal SampledTraffic Sampled() => new(StoreFiles.Instant(SampledAt), (Operations ?? []).Select(operation =>
        new SampledOperation(new OperationKey(operation.Operation), new SampledCalls([.. operation.Samples ?? []], operation.Calls))).ToValueList());
}

/// <summary>
/// The samples of an operation a replay writes: the operation (<c>POST /refunds</c>), their names and the calls they
/// represent.
/// </summary>
internal sealed record StoredSampledOperation(string Operation, List<string> Samples, int Calls);

/// <summary>An example a replay writes: its operation (<c>POST /refunds</c>) and its name.</summary>
internal sealed record StoredReplayedExample(string Operation, string Example);

/// <summary>A version proposed available on the mock (EP-003-S10): its API, its version and since when, in ISO-8601, UTC.</summary>
internal sealed record StoredAvailability(string Api, string Version, string Since)
{
    internal static StoredAvailability Of(MockAvailability availability) =>
        new(availability.Version.Name.Value, availability.Version.Version.Value, StoreFiles.InstantText(availability.Since));

    internal MockAvailability Availability() => new(ApiIdentity.Of(Api, Version), StoreFiles.Instant(Since));
}

/// <summary>
/// The calls of each version by calling service a pass counted (EP-003-S11): when, in ISO-8601, UTC, and for each service
/// and version of an API, its calls. Absent before the first count. Names and numbers only (NFR-02).
/// </summary>
internal sealed record StoredVersionCalls(string CountedAt, List<StoredVersionCall> Services)
{
    internal static StoredVersionCalls? Of(VersionCalls calls) => calls.CountedAt is { } at
        ? new(StoreFiles.InstantText(at), [.. calls.Select(call => new StoredVersionCall(call.Api.Name.Value, call.Api.Version.Value, call.Service.Text, call.Calls))])
        : null;

    internal VersionCalls VersionCalls() =>
        Domain.Catalogue.VersionCalls.Counted(StoreFiles.Instant(CountedAt), Services.Select(call => new VersionCall(ApiIdentity.Of(call.Api, call.Version), new ServiceName(call.Service), call.Calls)));
}

/// <summary>The calls a service made of a version of an API.</summary>
internal sealed record StoredVersionCall(string Api, string Version, string Service, int Calls);

/// <summary>The JSON of the catalogue document, generated at build time (Native AOT, no reflection): camel-case names, every field but the import date, the audit, the proposed contract, the divergences and the examples required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredCatalogue))]
internal sealed partial class StoredCatalogueJson : JsonSerializerContext;
