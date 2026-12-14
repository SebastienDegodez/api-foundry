using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The counts of each replica kept as files in the directory shared by the replicas (<c>foundry.decisions.directory</c>):
/// <c>&lt;team space&gt;/traffic-counts/&lt;replica&gt;.json</c>, one per replica and per start, written beside then moved
/// in place, so that a reader sees the former or the next document whole (FR-102, FR-103, NFR-02). Names and numbers
/// only: operations, fields, places and rules, hours, counts, never a value. A document read stays in memory with the
/// fingerprint of its file (last write and length) and is read again only once that fingerprint changes. A document it
/// cannot read (written by a later version) counts as none and is reported to <c>skipped</c>. Never through a link.
/// </summary>
public sealed class FileReplicaTrafficCounts : IReplicaTrafficCountsRepository
{
    /// <summary>The folder of a team space that holds the counts of its replicas.</summary>
    internal const string Folder = "traffic-counts";

    private const string Extension = ".json";

    private readonly string directory;
    private readonly Action<string> skipped;
    private readonly ConcurrentDictionary<string, KeptCounts> kept = new(StringComparer.Ordinal);

    /// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public FileReplicaTrafficCounts(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public ReplicaTrafficCounts? Find(TeamSpaceId teamSpaceId, ReplicaId replica)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(replica);
        return Read(teamSpaceId, FileOf(teamSpaceId, replica.Value));
    }

    public async ValueTask<ReplicaTrafficCounts?> FindAsync(TeamSpaceId teamSpaceId, ReplicaId replica, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(replica);
        return await ReadAsync(teamSpaceId, FileOf(teamSpaceId, replica.Value), cancellationToken);
    }

    public IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var folder = FolderOf(teamSpaceId);
        StoreFiles.RefuseLinks(folder);
        return Directory.Exists(folder)
            ? [.. Directory.EnumerateFiles(folder, "*" + Extension).Order(StringComparer.Ordinal).Select(file => Read(teamSpaceId, file)).OfType<ReplicaTrafficCounts>()]
            : [];
    }

    public async ValueTask<IReadOnlyList<ReplicaTrafficCounts>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var folder = FolderOf(teamSpaceId);
        StoreFiles.RefuseLinks(folder);
        if (!Directory.Exists(folder))
        {
            return [];
        }

        List<ReplicaTrafficCounts> counts = [];
        foreach (var file in Directory.EnumerateFiles(folder, "*" + Extension).Order(StringComparer.Ordinal))
        {
            if (await ReadAsync(teamSpaceId, file, cancellationToken) is { } read)
            {
                counts.Add(read);
            }
        }

        return counts;
    }

    public IReadOnlySet<TeamSpaceId> TeamSpaces() =>
        Directory.Exists(directory)
            ? Directory.EnumerateDirectories(directory)
                .Select(Path.GetFileName)
                .Where(TeamSpaceId.IsTeamSpace)
                .Select(name => new TeamSpaceId(name!))
                .Where(teamSpaceId => Directory.Exists(FolderOf(teamSpaceId)))
                .ToHashSet()
            : new HashSet<TeamSpaceId>();

    public void Save(ReplicaTrafficCounts counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        var file = FileOf(teamSpaceId, stored.Replica);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            StoreFiles.RefuseLinks(file);
            StoreFiles.Replace(file, Document(stored));
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask SaveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        var file = FileOf(teamSpaceId, stored.Replica);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await StoreFiles.ReplaceAsync(file, Document(stored), cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Remove(ReplicaTrafficCounts counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        var file = FileOf(teamSpaceId, stored.Replica);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            StoreFiles.RefuseLinks(file);
            File.Delete(file);
            kept.TryRemove(file, out _);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask RemoveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        var file = FileOf(teamSpaceId, stored.Replica);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            File.Delete(file);
            kept.TryRemove(file, out _);
        }
        finally
        {
            gate.Release();
        }
    }

    public ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        // Listing the folders has no asynchronous form in .NET: it reads the names only, never a document.
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(TeamSpaces());
    }

    private string FolderOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, Folder);

    private string FileOf(TeamSpaceId teamSpaceId, string replica) => Path.Combine(FolderOf(teamSpaceId), replica + Extension);

    /// <summary>The counts of that file of the team space, from memory while its fingerprint holds; none without a file or one it cannot read.</summary>
    private ReplicaTrafficCounts? Read(TeamSpaceId teamSpaceId, string file)
    {
        StoreFiles.RefuseLinks(file);
        var fingerprint = DocumentFingerprint.Of(file);
        if (fingerprint is null)
        {
            return null;
        }

        var known = Fresh(file, fingerprint) ?? Keep(file, new KeptCounts(fingerprint, Parsed(file)));
        return Recalled(teamSpaceId, file, known.Counts);
    }

    /// <summary>The asynchronous form of <see cref="Read(TeamSpaceId, string)"/>: the same memory, the document read asynchronously.</summary>
    private async Task<ReplicaTrafficCounts?> ReadAsync(TeamSpaceId teamSpaceId, string file, CancellationToken cancellationToken)
    {
        StoreFiles.RefuseLinks(file);
        var fingerprint = DocumentFingerprint.Of(file);
        if (fingerprint is null)
        {
            return null;
        }

        var known = Fresh(file, fingerprint) ?? Keep(file, new KeptCounts(fingerprint, await ParsedAsync(file, cancellationToken)));
        return Recalled(teamSpaceId, file, known.Counts);
    }

    /// <summary>The counts kept for the file while its fingerprint is the one of the file now; none when it must be read again.</summary>
    private KeptCounts? Fresh(string file, DocumentFingerprint fingerprint) =>
        kept.TryGetValue(file, out var known) && known.Fingerprint == fingerprint ? known : null;

    private KeptCounts Keep(string file, KeptCounts counts)
    {
        kept[file] = counts;
        return counts;
    }

    private StoredReplicaCounts? Parsed(string file)
    {
        try
        {
            return Decoded(File.ReadAllBytes(file));
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable traffic counts {file}: {unreadable.Message}");
            return null;
        }
    }

    /// <summary>The asynchronous form of <see cref="Parsed"/>: the same document, read asynchronously; a cancelled read is not a document it cannot read.</summary>
    private async Task<StoredReplicaCounts?> ParsedAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            return Decoded(await File.ReadAllBytesAsync(file, cancellationToken));
        }
        catch (Exception unreadable) when (unreadable is not OperationCanceledException && !StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable traffic counts {file}: {unreadable.Message}");
            return null;
        }
    }

    /// <summary>The counts the document holds, none when it holds none; the same for the synchronous and the asynchronous reads.</summary>
    private static StoredReplicaCounts? Decoded(byte[] document) =>
        JsonSerializer.Deserialize(document, StoredReplicaCountsJson.Default.StoredReplicaCounts);

    /// <summary>The document written for the counts: the same bytes for the synchronous and the asynchronous writes.</summary>
    private static byte[] Document(StoredReplicaCounts stored) =>
        JsonSerializer.SerializeToUtf8Bytes(stored, StoredReplicaCountsJson.Default.StoredReplicaCounts);

    private ReplicaTrafficCounts? Recalled(TeamSpaceId teamSpaceId, string file, StoredReplicaCounts? stored)
    {
        try
        {
            return stored?.Counts(teamSpaceId);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable traffic counts {file}: {unreadable.Message}");
            return null;
        }
    }

    /// <summary>The document read and the fingerprint of its file; none when it could not be read.</summary>
    private sealed record KeptCounts(DocumentFingerprint Fingerprint, StoredReplicaCounts? Counts);
}

/// <summary>
/// The counts of a replica as a file: the replica, since when it counts, the last reception counted, its hours. Its team
/// space is its folder. Additions only.
/// </summary>
internal sealed record StoredReplicaCounts(string Replica, string Since, string Last, List<StoredCountedHour> Hours)
{
    /// <summary>The team space of the counts and their file.</summary>
    internal static (TeamSpaceId TeamSpaceId, StoredReplicaCounts Stored) Of(ReplicaTrafficCounts counts)
    {
        var recording = new Recording();
        counts.RecordTo(recording);
        return recording.Stored();
    }

    internal ReplicaTrafficCounts Counts(TeamSpaceId teamSpaceId) => ReplicaTrafficCounts.Recall(
        teamSpaceId,
        new ReplicaId(Replica),
        new CountedReceptions(
            new CountedPeriod(new CountingSince(StoreFiles.Instant(Since)), StoreFiles.Instant(Last)),
            HourlyCounts.Of(Hours.Select(hour => hour.Entry()))));

    private sealed class Recording : IReplicaTrafficCountsRecording
    {
        private readonly List<StoredCountedHour> hours = [];
        private TeamSpaceId? teamSpaceId;
        private string replica = string.Empty;
        private CountedPeriod? period;

        public void Identity(TeamSpaceId teamSpaceId, ReplicaId replica)
        {
            this.teamSpaceId = teamSpaceId;
            this.replica = replica.Value;
        }

        public void Period(CountedPeriod period) => this.period = period;

        public ITrafficCountsRecording Hour(ApiHour hour)
        {
            var stored = StoredCountedHour.Of(hour);
            hours.Add(stored);
            return stored;
        }

        public (TeamSpaceId, StoredReplicaCounts) Stored() => (teamSpaceId!, new(
            replica, StoreFiles.InstantText(period!.Since.Start), StoreFiles.InstantText(period.Last),
            [.. hours.Select(hour => hour.Ordered())
                .OrderBy(hour => hour.Hour, StringComparer.Ordinal)
                .ThenBy(hour => hour.Api, StringComparer.Ordinal)
                .ThenBy(hour => hour.Version, StringComparer.Ordinal)]));
    }
}

/// <summary>
/// The counts of one API in one hour: the API, its version, the start of the hour in UTC, and its counts, told to it one
/// by one when written.
/// </summary>
internal sealed record StoredCountedHour(string Api, string Version, string Hour, List<StoredCount> Counts) : ITrafficCountsRecording
{
    internal static StoredCountedHour Of(ApiHour hour) =>
        new(hour.Api.Name.Value, hour.Api.Version.Value, StoreFiles.InstantText(hour.Hour.Start), []);

    public void Operation(OperationKey operation, CallCount calls) => Counts.Add(StoredCount.OfOperation(operation, calls));

    public void Field(OperationKey operation, BodyFieldPlace field, CallCount calls) => Counts.Add(StoredCount.OfField(operation, field, calls));

    public void Divergence(OperationKey operation, DivergenceKey divergence, CallCount calls) =>
        Counts.Add(StoredCount.OfDivergence(operation, divergence, calls));

    public void Caller(OperationKey operation, CallerName caller, CallCount calls) => Counts.Add(StoredCount.OfCaller(operation, caller, calls));

    /// <summary>The same hour, its counts in the order of the file.</summary>
    internal StoredCountedHour Ordered() => this with { Counts = [.. Counts.OrderBy(count => count.Order(), StringComparer.Ordinal)] };

    internal KeyValuePair<ApiHour, ApiTrafficCounts> Entry() => KeyValuePair.Create(
        new ApiHour(ApiIdentity.Of(Api, Version), CountedHour.Of(StoreFiles.Instant(Hour))),
        ApiTrafficCounts.Of(Counts.Select(count => count.Entry())));
}

/// <summary>
/// One count: its kind (<c>OPERATION</c>, the calls of the operation; <c>FIELD</c>, the calls a declared body field appears
/// in; <c>DIVERGENCE</c>, the calls of a divergence; <c>CALLER</c>, the calls a named service made), its operation, its
/// part, the location and path of its field, and its rule when it has one, the name of its caller when it has one, and its
/// calls. Names and numbers only.
/// </summary>
internal sealed record StoredCount(
    string Kind,
    string Operation,
    int Calls,
    string? Part = null,
    string? Location = null,
    List<string>? Path = null,
    string? Rule = null,
    string? Caller = null)
{
    private const string OperationKind = "OPERATION";
    private const string FieldKind = "FIELD";
    private const string DivergenceKind = "DIVERGENCE";
    private const string CallerKind = "CALLER";

    internal static StoredCount OfOperation(OperationKey operation, CallCount calls) => new(OperationKind, operation.Value, calls.Value);

    internal static StoredCount OfField(OperationKey operation, BodyFieldPlace field, CallCount calls) =>
        new(FieldKind, operation.Value, calls.Value, field.Part, Path: [.. field.Path.Names]);

    internal static StoredCount OfDivergence(OperationKey operation, DivergenceKey divergence, CallCount calls)
    {
        var place = divergence.Place;
        return new(DivergenceKind, operation.Value, calls.Value, place.Part,
            StoreFiles.ConstantName(place.Field.Location.Identifier()), [.. place.Field.Names.Names],
            StoreFiles.ConstantName(divergence.Rule.Identifier()));
    }

    internal static StoredCount OfCaller(OperationKey operation, CallerName caller, CallCount calls) =>
        new(CallerKind, operation.Value, calls.Value, Caller: caller.Value);

    internal KeyValuePair<ICountedTraffic, CallCount> Entry() => KeyValuePair.Create(Counted(), new CallCount(Calls));

    /// <summary>The order of the counts in the file: by kind, operation, part, path, rule and caller.</summary>
    internal string Order() =>
        string.Join('\u0001', Kind, Operation, Part ?? string.Empty, Location ?? string.Empty, string.Join('.', Path ?? []), Rule ?? string.Empty, Caller ?? string.Empty);

    // Stryker disable once String : exception message, the document is skipped and the text only goes to the log
    private ICountedTraffic Counted() => Kind switch
    {
        OperationKind => new CountedOperation(new OperationKey(Operation)),
        FieldKind => new CountedField(new OperationKey(Operation), new BodyFieldPlace(PartOf(), new FieldPath([.. Path ?? []]))),
        DivergenceKind => new CountedDivergence(new OperationKey(Operation), new DivergenceKey(Place(), StoreFiles.Named(Rule, DivergenceRule.Values, rule => rule.Identifier()))),
        CallerKind => new CountedCaller(new OperationKey(Operation), new CallerName(CallerOf())),
        _ => throw new FormatException("Unknown kind of count: " + Kind),
    };

    // Stryker disable once String : exception message, the document is skipped and the text only goes to the log
    private string PartOf() => Part ?? throw new FormatException("A count without part");

    // Stryker disable once String : exception message, the document is skipped and the text only goes to the log
    private string CallerOf() => Caller ?? throw new FormatException("A count of a caller without its name");

    private DivergencePlace Place() => new(PartOf(), new DivergenceField(ParsedLocation(), new FieldPath([.. Path ?? []])));

    // Stryker disable once String : exception message, the document is skipped and the text only goes to the log
    private DivergenceLocation ParsedLocation() =>
        Enum.GetValues<DivergenceLocation>()
            .Where(location => StoreFiles.ConstantName(location.Identifier()) == Location)
            .Select(location => (DivergenceLocation?)location)
            .FirstOrDefault()
        ?? throw new FormatException("Unknown location: " + Location);
}

/// <summary>The JSON of the counts of a replica, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredReplicaCounts))]
internal sealed partial class StoredReplicaCountsJson : JsonSerializerContext;
