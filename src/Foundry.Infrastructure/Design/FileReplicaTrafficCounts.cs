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
        return Read(FileOf(teamSpaceId, replica.Value));
    }

    public IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var folder = FolderOf(teamSpaceId);
        StoreFiles.RefuseLinks(folder);
        return Directory.Exists(folder)
            ? [.. Directory.EnumerateFiles(folder, "*" + Extension).Order(StringComparer.Ordinal).Select(Read).OfType<ReplicaTrafficCounts>()]
            : [];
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

    public void Save(TeamSpaceId teamSpaceId, ReplicaTrafficCounts counts)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(counts);
        var stored = StoredReplicaCounts.Of(counts);
        var file = FileOf(teamSpaceId, stored.Replica);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        lock (StoreFiles.InProcess(file))
        {
            StoreFiles.RefuseLinks(file);
            StoreFiles.Replace(file, JsonSerializer.SerializeToUtf8Bytes(stored, StoredReplicaCountsJson.Default.StoredReplicaCounts));
        }
    }

    public void Remove(TeamSpaceId teamSpaceId, ReplicaTrafficCounts counts)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(counts);
        var file = FileOf(teamSpaceId, StoredReplicaCounts.Of(counts).Replica);
        lock (StoreFiles.InProcess(file))
        {
            StoreFiles.RefuseLinks(file);
            File.Delete(file);
            kept.TryRemove(file, out _);
        }
    }

    private string FolderOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, Folder);

    private string FileOf(TeamSpaceId teamSpaceId, string replica) => Path.Combine(FolderOf(teamSpaceId), replica + Extension);

    /// <summary>The counts of that file, from memory while its fingerprint holds; none without a file or one it cannot read.</summary>
    private ReplicaTrafficCounts? Read(string file)
    {
        StoreFiles.RefuseLinks(file);
        var fingerprint = DocumentFingerprint.Of(file);
        if (fingerprint is null)
        {
            return null;
        }

        if (!kept.TryGetValue(file, out var known) || known.Fingerprint != fingerprint)
        {
            known = new KeptCounts(fingerprint, Parsed(file));
            kept[file] = known;
        }

        return Recalled(file, known.Counts);
    }

    private StoredReplicaCounts? Parsed(string file)
    {
        try
        {
            return JsonSerializer.Deserialize(File.ReadAllBytes(file), StoredReplicaCountsJson.Default.StoredReplicaCounts);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable traffic counts {file}: {unreadable.Message}");
            return null;
        }
    }

    private ReplicaTrafficCounts? Recalled(string file, StoredReplicaCounts? stored)
    {
        try
        {
            return stored?.Counts();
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

/// <summary>The counts of a replica as a file: the replica, since when it counts, the last reception counted, its hours. Additions only.</summary>
internal sealed record StoredReplicaCounts(string Replica, string Since, string Last, List<StoredCountSlice> Slices)
{
    internal static StoredReplicaCounts Of(ReplicaTrafficCounts counts)
    {
        var recording = new Recording();
        counts.RecordTo(recording);
        return recording.Stored();
    }

    internal ReplicaTrafficCounts Counts() => ReplicaTrafficCounts.Recall(
        new ReplicaId(Replica),
        new CountedReceptions(
            new CountedPeriod(StoreFiles.Instant(Since), StoreFiles.Instant(Last)),
            SliceCounts.Of(Slices.Select(slice => slice.Entry()))));

    private sealed class Recording : IReplicaTrafficCountsRecording
    {
        private readonly List<StoredCountSlice> slices = [];
        private string replica = string.Empty;
        private CountedPeriod? period;

        public void Replica(ReplicaId replica, CountedPeriod period)
        {
            this.replica = replica.Value;
            this.period = period;
        }

        public void Slice(ApiSlice slice, OperationCounts counts) => slices.Add(StoredCountSlice.Of(slice, counts));

        public StoredReplicaCounts Stored() => new(
            replica, StoreFiles.InstantText(period!.Since), StoreFiles.InstantText(period.Last),
            [.. slices.OrderBy(slice => slice.Hour, StringComparer.Ordinal).ThenBy(slice => slice.Api, StringComparer.Ordinal).ThenBy(slice => slice.Version, StringComparer.Ordinal)]);
    }
}

/// <summary>The counts of one API in one hour: the API, its version, the start of the hour in UTC, and its counts.</summary>
internal sealed record StoredCountSlice(string Api, string Version, string Hour, List<StoredCount> Counts)
{
    internal static StoredCountSlice Of(ApiSlice slice, OperationCounts counts) => new(
        slice.Api.Name.Value, slice.Api.Version.Value, StoreFiles.InstantText(slice.Slice.Start),
        [.. counts.Entries().Select(StoredCount.Of).OrderBy(count => count.Order(), StringComparer.Ordinal)]);

    internal KeyValuePair<ApiSlice, OperationCounts> Entry() => KeyValuePair.Create(
        new ApiSlice(ApiIdentity.Of(Api, Version), CountSlice.Of(StoreFiles.Instant(Hour))),
        OperationCounts.Of(Counts.Select(count => count.Entry())));
}

/// <summary>
/// One count: its kind (<c>OPERATION</c>, the calls of the operation; <c>FIELD</c>, the calls a declared body field appears
/// in; <c>DIVERGENCE</c>, the calls of a divergence), its operation, its part, location, path and rule when it has one, and
/// its calls. Names and numbers only.
/// </summary>
internal sealed record StoredCount(
    string Kind, string Operation, int Calls, string? Part = null, string? Location = null, List<string>? Path = null, string? Rule = null)
{
    private const string OperationKind = "OPERATION";
    private const string FieldKind = "FIELD";
    private const string DivergenceKind = "DIVERGENCE";

    internal static StoredCount Of(KeyValuePair<ICountedTraffic, CallCount> count) => count.Key switch
    {
        CountedField field => new(FieldKind, field.Operation.Value, count.Value.Value, field.Field.Part,
            StoreFiles.ConstantName(field.Field.Field.Location.Identifier()), [.. field.Field.Field.Names.Names]),
        CountedDivergence divergence => new(DivergenceKind, divergence.Operation.Value, count.Value.Value, divergence.Divergence.Place.Part,
            StoreFiles.ConstantName(divergence.Divergence.Place.Field.Location.Identifier()), [.. divergence.Divergence.Place.Field.Names.Names],
            StoreFiles.ConstantName(divergence.Divergence.Rule.Identifier())),
        _ => new(OperationKind, count.Key.Operation.Value, count.Value.Value),
    };

    internal KeyValuePair<ICountedTraffic, CallCount> Entry() => KeyValuePair.Create(Counted(), new CallCount(Calls));

    /// <summary>The order of the counts in the file: by kind, operation, part, path and rule.</summary>
    internal string Order() => string.Join('\u0001', Kind, Operation, Part ?? string.Empty, Location ?? string.Empty, string.Join('.', Path ?? []), Rule ?? string.Empty);

    // Stryker disable once String : exception message, the document is skipped and the text only goes to the log
    private ICountedTraffic Counted() => Kind switch
    {
        OperationKind => new CountedOperation(new OperationKey(Operation)),
        FieldKind => new CountedField(new OperationKey(Operation), Place()),
        DivergenceKind => new CountedDivergence(new OperationKey(Operation), new DivergenceKey(Place(), StoreFiles.Named(Rule, DivergenceRule.Values, rule => rule.Identifier()))),
        _ => throw new FormatException("Unknown kind of count: " + Kind),
    };

    // Stryker disable once String : exception message, the document is skipped and the text only goes to the log
    private DivergencePlace Place() => new(
        Part ?? throw new FormatException("A count without part"), new DivergenceField(Where(), new FieldPath([.. Path ?? []])));

    // Stryker disable once String : exception message, the document is skipped and the text only goes to the log
    private DivergenceLocation Where() =>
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
