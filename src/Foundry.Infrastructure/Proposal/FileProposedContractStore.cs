using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposed contracts of every team space, kept on disk so that they survive a restart and every replica sharing the
/// directory serves the same ones: one JSON document per proposed contract in
/// <c>&lt;foundry.decisions.directory&gt;/&lt;team space&gt;/proposed-contracts/&lt;id&gt;.json</c>, never purged (FR-107,
/// decision Q3: a decided contract is a trace of a decision, as the decision journal).
/// <para>
/// The document keeps the structure the contract holds, never a value observed in the traffic (NFR-02). Its name is the
/// id, a SHA-256 in hexadecimal: any other id names no document. A <see cref="Find"/> reads the document and rebuilds a
/// contract of its own, remembering the digest of what it read. A <see cref="Save"/>, under a lock of that document (a
/// <see cref="Lock"/> in this process, an exclusive lock file <c>&lt;id&gt;.json.lock</c> for the other replicas), writes a
/// contract never found only when no document of its id is kept (it never overwrites one), and refuses with
/// <see cref="ProposalChangedMeanwhileException"/> a found contract whose document changed or disappeared since: two
/// decisions on one contract serialise and the later one is told. The next document is written beside the former and moved
/// in place. A document that is not JSON, invalid, larger than <see cref="MaximumDocumentBytes"/> or a link reads as absent
/// and is reported to <c>skipped</c>. A team space reads only its own contracts (P-I4, §11 Isolation).
/// </para>
/// </summary>
public sealed class FileProposedContractStore : IProposedContractRepository, IProposedContractSpacesGateway
{
    /// <summary>The largest document read, in bytes: a larger file is not a contract this store wrote.</summary>
    public const int MaximumDocumentBytes = 16 * 1024 * 1024;

    private const string Folder = "proposed-contracts";
    private const string Suffix = ".json";
    private const int DigestLength = 64;

    // The digest of the document each contract was found from, by identity: gone with the contract. Static, so that a
    // contract found through one store instance and saved through another is checked too.
    private static readonly ConditionalWeakTable<ProposedContract, string> LoadedFrom = [];

    private readonly string directory;
    private readonly Action<string> skipped;
    private readonly TimeSpan patience;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document was skipped; a warning on the standard error by default.</param>
    /// <param name="patience">How long a save waits for the lock of another replica (30 seconds).</param>
    public FileProposedContractStore(string directory, Action<string>? skipped = null, TimeSpan? patience = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
        this.skipped = skipped ?? StoreFiles.Warn;
        this.patience = patience ?? StoreFiles.LockPatience;
    }

    public ProposedContract? Find(ProposedContractId id, TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        if (!IsDigest(id.Value))
        {
            return null;
        }

        var document = DocumentOf(teamSpaceId, id.Value);
        var contract = Recalled(document, Read(document));
        return contract is not null && contract.IsIdentifiedBy(id, teamSpaceId) ? contract : null;
    }

    public async ValueTask<ProposedContract?> FindAsync(ProposedContractId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        if (!IsDigest(id.Value))
        {
            return null;
        }

        var document = DocumentOf(teamSpaceId, id.Value);
        var contract = Recalled(document, await ReadAsync(document, cancellationToken).ConfigureAwait(false));
        return contract is not null && contract.IsIdentifiedBy(id, teamSpaceId) ? contract : null;
    }

    public void Save(ProposedContract contract)
    {
        var (document, written) = Prepared(contract);
        var gate = StoreFiles.InProcess(document);
        gate.Wait();
        try
        {
            using var exclusive = StoreFiles.Open(document + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, patience);
            if (Replaces(contract, Read(document)))
            {
                StoreFiles.Replace(document, written);
                LoadedFrom.AddOrUpdate(contract, Digest(written));
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken)
    {
        var (document, written) = Prepared(contract);
        var gate = StoreFiles.InProcess(document);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var exclusive = await StoreFiles.OpenAsync(document + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, cancellationToken, patience)
                .ConfigureAwait(false);
            if (Replaces(contract, await ReadAsync(document, cancellationToken).ConfigureAwait(false)))
            {
                await StoreFiles.ReplaceAsync(document, written, cancellationToken).ConfigureAwait(false);
                LoadedFrom.AddOrUpdate(contract, Digest(written));
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The document of the contract and what is written in it, for the synchronous and the asynchronous saves; its folder exists.</summary>
    private (string Document, byte[] Written) Prepared(ProposedContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        var stored = StoredProposedContract.Of(contract);
        if (!IsDigest(stored.Id))
        {
            throw new ArgumentException("A proposed contract is identified by the SHA-256 of its document, not " + stored.Id, nameof(contract));
        }

        var document = DocumentOf(new TeamSpaceId(stored.TeamSpace), stored.Id);
        var written = JsonSerializer.SerializeToUtf8Bytes(stored, StoredProposedContractJson.Documents.StoredProposedContract);
        if (written.Length > MaximumDocumentBytes)
        {
            throw new InvalidOperationException(
                $"The proposed contract {stored.Id} is {written.Length} bytes long once written: the store keeps at most {MaximumDocumentBytes} bytes a contract");
        }

        RefuseLinks(document);
        Directory.CreateDirectory(Path.GetDirectoryName(document)!);
        return (document, written);
    }

    public IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var documents = Documents(teamSpaceId);
        return [.. documents.Select(document => Recalled(document, Read(document))).OfType<ProposedContract>()
            .Where(contract => contract.BelongsTo(teamSpaceId))];
    }

    public async ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var contracts = new List<ProposedContract>();
        foreach (var document in Documents(teamSpaceId))
        {
            var contract = Recalled(document, await ReadAsync(document, cancellationToken).ConfigureAwait(false));
            if (contract is not null && contract.BelongsTo(teamSpaceId))
            {
                contracts.Add(contract);
            }
        }

        return contracts;
    }

    /// <summary>The documents of the team space in ordinal order; none when its folder is missing or a link.</summary>
    private IReadOnlyList<string> Documents(TeamSpaceId teamSpaceId)
    {
        var team = Path.Combine(directory, teamSpaceId.Value);
        var folder = Path.Combine(team, Folder);
        if (!Directory.Exists(folder) || StoreFiles.IsLink(team) || StoreFiles.IsLink(folder))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(folder, "*" + Suffix).Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// The team spaces holding a folder of proposed contracts, in ordinal order: a folder that names no team space (the
    /// catalogue's <c>.catalogue</c>, say) or a link is none (EP-001-S15).
    /// </summary>
    /// <summary>The asynchronous form of <see cref="TeamSpaces"/>: listing folders has no asynchronous form in .NET, so the list is read at once.</summary>
    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(TeamSpaces());
    }

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => !Directory.Exists(directory)
        ? []
        : [.. Directory.EnumerateDirectories(directory)
            .Select(Path.GetFileName)
            .Where(name => TeamSpaceId.IsTeamSpace(name) && !StoreFiles.IsLink(Path.Combine(directory, name!)) && Directory.Exists(Path.Combine(directory, name!, Folder)))
            .Order(StringComparer.Ordinal)
            .Select(name => new TeamSpaceId(name!))];

    /// <summary>
    /// Whether the contract may be written over what the document holds now: a contract never found only where no document
    /// is (an equal one kept meanwhile stays as it is); a found one only over the very document it was found from.
    /// </summary>
    private static bool Replaces(ProposedContract contract, byte[]? current)
    {
        if (!LoadedFrom.TryGetValue(contract, out var loaded))
        {
            return current is null;
        }

        if (current is null || Digest(current) != loaded)
        {
            throw new ProposalChangedMeanwhileException();
        }

        return true;
    }

    private ProposedContract? Recalled(string document, byte[]? content)
    {
        if (content is null)
        {
            return null;
        }

        try
        {
            var contract = (JsonSerializer.Deserialize(content, StoredProposedContractJson.Documents.StoredProposedContract)
                ?? throw new JsonException("an empty document")).Contract();
            LoadedFrom.AddOrUpdate(contract, Digest(content));
            return contract;
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
            skipped(Printable.Of($"Skipped the unreadable proposed contract {document}: {unreadable.Message}"));
            return null;
        }
    }

    /// <summary>The bytes of a regular document at most <see cref="MaximumDocumentBytes"/> long; null when absent, a link or too large.</summary>
    private byte[]? Read(string document)
    {
        if (!File.Exists(document) || IsLinked(document))
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(document, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length > MaximumDocumentBytes)
            {
                // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
                skipped(Printable.Of($"Skipped the proposed contract {document}: it is larger than {MaximumDocumentBytes} bytes"));
                return null;
            }

            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    /// <summary>The asynchronous form of <see cref="Read"/>: the document is read without blocking the thread.</summary>
    private async Task<byte[]?> ReadAsync(string document, CancellationToken cancellationToken)
    {
        if (!File.Exists(document) || IsLinked(document))
        {
            return null;
        }

        try
        {
            await using var stream = new FileStream(document, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 4096, useAsync: true);
            if (stream.Length > MaximumDocumentBytes)
            {
                // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
                skipped(Printable.Of($"Skipped the proposed contract {document}: it is larger than {MaximumDocumentBytes} bytes"));
                return null;
            }

            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            return buffer.ToArray();
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    private string DocumentOf(TeamSpaceId teamSpaceId, string id) => Path.Combine(directory, teamSpaceId.Value, Folder, id + Suffix);

    /// <summary>The document, its folder or its team folder is a link.</summary>
    private static bool IsLinked(string document)
    {
        var folder = Path.GetDirectoryName(document)!;
        return StoreFiles.IsLink(document) || StoreFiles.IsLink(folder) || StoreFiles.IsLink(Path.GetDirectoryName(folder)!);
    }

    /// <summary>Saving through a link could write outside the store: refused.</summary>
    private static void RefuseLinks(string document)
    {
        if (IsLinked(document))
        {
            // Stryker disable once String : exception message, read by no behaviour (Sebastien, 2026-12-06)
            throw new IOException("The proposed contract store refuses a link: " + document);
        }
    }

    /// <summary>A SHA-256 in lower-case hexadecimal: the only names this store gives a document, never a path.</summary>
    internal static bool IsDigest(string id) =>
        id.Length == DigestLength && id.All(character => char.IsAsciiDigit(character) || character is >= 'a' and <= 'f');

    private static string Digest(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));
}

/// <summary>
/// One proposed contract as its file holds it: plain fields, never the domain objects themselves, so that a domain
/// refactoring does not change the files; structure only, never a value observed in the traffic (NFR-02). Additions only.
/// </summary>
internal sealed record StoredProposedContract(
    string Id,
    string TeamSpace,
    string Flow,
    string File,
    string ProposedAt,
    List<StoredProposedOperation> Operations,
    string Document,
    StoredRuling? Ruling = null)
{
    internal static StoredProposedContract Of(ProposedContract contract)
    {
        var recorder = new Recorder();
        contract.RecordTo(recorder);
        return recorder.Stored();
    }

    internal ProposedContract Contract() => ProposedContract.Recall(
        new ProposedContractId(Id),
        new TeamSpaceId(TeamSpace),
        new ProposedContractContent(
            new ProposedFlow(new TrafficFlowName(Flow), new ItemName(File)),
            new ContractStructure(new ProposedOperations(Operations.Select(operation => operation.Operation())), new DocumentText(Document))),
        new ReviewTimeline(StoreFiles.Instant(ProposedAt), Ruling?.Ruling()));

    private sealed class Recorder : IProposedContractRecording
    {
        private ProposedContractId? id;
        private TeamSpaceId? teamSpace;
        private ProposedContractContent? content;
        private ReviewTimeline? timeline;

        public void Identity(ProposedContractId id, TeamSpaceId teamSpaceId)
        {
            this.id = id;
            teamSpace = teamSpaceId;
        }

        public void Content(ProposedContractContent content) => this.content = content;

        public void Timeline(ReviewTimeline timeline) => this.timeline = timeline;

        internal StoredProposedContract Stored() => new(
            id!.Value,
            teamSpace!.Value,
            content!.Flow.Name.Value,
            content.Flow.File.Value,
            StoreFiles.InstantText(timeline!.ProposedAt),
            [.. content.Structure.Operations.Map(StoredProposedOperation.Of)],
            content.Structure.Document.Value,
            timeline.Ruling is { } ruling ? StoredRuling.Of(ruling) : null);
    }
}

/// <summary>One operation: its method, path pattern, calls and fields.</summary>
internal sealed record StoredProposedOperation(string Method, string Path, int Calls, List<StoredProposedField> Fields)
{
    internal static StoredProposedOperation Of(ProposedOperation operation) => new(operation.Route.Method.Value,
        operation.Route.Path.Value, operation.Evidence.Calls.Count, [.. operation.Evidence.Fields.Map(StoredProposedField.Of)]);

    internal ProposedOperation Operation() => new(
        new OperationRoute(new RouteMethod(Method), new RoutePath(Path)),
        new OperationEvidence(new CallsSeen(Calls), new ProposedFields(Fields.Select(field => field.Field()))));
}

/// <summary>One field: its place, path, whether required, and the types it was seen with; never a value.</summary>
internal sealed record StoredProposedField(string Place, string Path, bool Required, List<string> Types)
{
    internal static StoredProposedField Of(ProposedField field) => new(field.Placement.Place.Value, field.Placement.Path.Value,
        field.Schema.Presence == FieldPresence.Required, [.. field.Schema.Types.Names()]);

    internal ProposedField Field() => new(
        new FieldPlacement(new BodyPlace(Place), new BodyPath(Path)),
        new FieldSchema(Required ? FieldPresence.Required : FieldPresence.Optional, new FieldTypes(Types.Select(type => new FieldType(type)))));
}

/// <summary>The decision on a contract: <c>ACCEPTED</c> or <c>REJECTED</c>, the reason, who and when.</summary>
internal sealed record StoredRuling(string Decision, string Reason, string Reviewer, string DecidedAt)
{
    private static readonly VerdictKind[] Kinds = [VerdictKind.Accepted, VerdictKind.Rejected];

    internal static StoredRuling Of(Ruling ruling) => new(StoreFiles.ConstantName(ruling.Verdict.Decision.ToString()),
        ruling.Verdict.Reason.Text, ruling.Stamp.Reviewer.Name, StoreFiles.InstantText(ruling.Stamp.DecidedAt));

    internal Ruling Ruling() => new(
        new Verdict(StoreFiles.Named(Decision, Kinds, kind => kind.ToString()), new DecisionReason(Reason)),
        new DecisionStamp(new Reviewer(Reviewer), StoreFiles.Instant(DecidedAt)));
}

/// <summary>The JSON of a proposed contract, generated at build time (Native AOT, no reflection).</summary>
[JsonSerializable(typeof(StoredProposedContract))]
internal sealed partial class StoredProposedContractJson : JsonSerializerContext
{
    /// <summary>camelCase names, the text as it is (no <c>\uXXXX</c> for accents), every field required, no null written.</summary>
    public static StoredProposedContractJson Documents { get; } = new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    });
}
