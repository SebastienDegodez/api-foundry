using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposals of every team space, kept on disk so that they survive a restart and every replica sharing the directory
/// serves the same ones (EP-008-S06, PRD §11 Scalability): one JSON document per proposal in
/// <c>&lt;directory&gt;/&lt;team space&gt;/proposals/&lt;SHA-256 of its id&gt;.json</c>, with the time it was first saved.
/// <para>
/// Every <see cref="Find"/> reads the document and rebuilds a proposal of its own (never a shared live aggregate) and
/// remembers the digest of what it read. A <see cref="Save"/>, under a lock of that proposal (a <see cref="Lock"/> in this
/// process, an exclusive <see cref="FileShare.None"/> lock file for the other replicas), refuses with
/// <see cref="ProposalChangedMeanwhileException"/> a proposal whose document changed or disappeared since it was loaded:
/// two requests on one proposal serialise and the later one is told, never silently overwriting the first. A proposal
/// never loaded (a submission) is written as it is. The next document is written beside the former and moved in place:
/// a reader sees the former or the next document whole, a crash while writing keeps the former. A document that is
/// oversized, not JSON, or invalid, or a link, reads as absent and is reported to <c>skipped</c>. A team space reads
/// only its own proposals (P-I4, §11 Isolation).
/// </para>
/// <see cref="ForgetSubmittedBefore"/> forgets, one proposal at a time under that same lock, the proposals first
/// submitted before a time (the retention, PRD §11 Données, H3): the document goes and its <c>.lock</c> file stays (a lock
/// file removed while held would let two replicas hold two files of one name), a failure on one document is reported to
/// <c>skipped</c> and the next is tried, a link is never followed nor removed, and nothing outside <c>&lt;directory&gt;/&lt;team space&gt;/proposals</c> is touched.
/// <see cref="RepositoryUnitOfWork"/> makes it the unit of work of a command.
/// </summary>
public sealed class FileProposalStore : IProposalRepository, IKeptProposalsGateway
{
    /// <summary>The largest document read, in bytes: a larger file is not a proposal this store wrote.</summary>
    public const int MaximumDocumentBytes = 16 * 1024 * 1024;

    private const string ProposalsFolder = "proposals";
    private const string Suffix = ".json";
    private static readonly TimeSpan DefaultLockPatience = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan LockRetry = TimeSpan.FromMilliseconds(5);

    // The text as it is (no \uXXXX for accents): a document stays about the size of its text, so the limit of reading
    // and the limit of writing agree. The names and omissions come from the generated context's own options.
    private static readonly StoredProposalJson Json = new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    });

    // One lock per document file for the whole process, so that two stores on one directory serialise too.
    private static readonly ConcurrentDictionary<string, Lock> InProcessLocks = new(StringComparer.Ordinal);

    private readonly string directory;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;
    private readonly TimeSpan lockPatience;

    // The digest of the document each proposal was loaded from, by identity: gone with the proposal. Static, so that a
    // proposal found through one store instance and saved through another is checked too.
    private static readonly ConditionalWeakTable<Domain.Proposal.Proposal, string> LoadedFrom = [];

    /// <param name="directory">The folder holding every team space.</param>
    /// <param name="time">The clock stamping the first save of a proposal.</param>
    /// <param name="skipped">Told, from any thread, why a document was skipped.</param>
    /// <param name="lockPatience">How long a save waits for the lock of another replica before giving up (30 seconds).</param>
    public FileProposalStore(string directory, TimeProvider? time = null, Action<string>? skipped = null,
        TimeSpan? lockPatience = null)
    {
        this.lockPatience = lockPatience ?? DefaultLockPatience;
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? (_ => { });
    }

    public Domain.Proposal.Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId)
    {
        var proposal = Load(DocumentOf(teamSpaceId, id))?.Proposal;
        return proposal is not null && proposal.IsIdentifiedBy(id, teamSpaceId) ? proposal : null;
    }

    public void Save(Domain.Proposal.Proposal proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var stored = StoredProposal.Of(proposal, DateTimeOffset.UnixEpoch);
        var document = DocumentOf(new TeamSpaceId(stored.TeamSpace), new ProposalId(stored.Id));
        LoadedFrom.TryGetValue(proposal, out var loaded);
        RefuseLinks(document);
        Directory.CreateDirectory(Path.GetDirectoryName(document)!);
        RefuseLinks(document);
        lock (InProcessLocks.GetOrAdd(document, _ => new Lock()))
        {
            using var exclusive = Exclusive(document + ".lock");
            var current = Read(document);
            if (loaded is not null && (current is null || Digest(current) != loaded))
            {
                throw new ProposalChangedMeanwhileException();
            }

            var submittedAt = Parsed(document, current)?.Submitted() ?? time.GetUtcNow();
            var written = JsonSerializer.SerializeToUtf8Bytes(
                stored with { SubmittedAt = submittedAt.ToUniversalTime().ToString("O", System.Globalization.CultureInfo.InvariantCulture) },
                Json.StoredProposal);
            if (written.Length > MaximumDocumentBytes)
            {
                throw new InvalidOperationException(
                    $"The proposal {stored.Id} is {written.Length} bytes long once written: the store keeps at most {MaximumDocumentBytes} bytes a proposal");
            }

            Replace(document, written);
            LoadedFrom.AddOrUpdate(proposal, Digest(written));
        }
    }

    public IReadOnlyList<Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId)
    {
        var team = Path.Combine(directory, teamSpaceId.Value);
        var proposals = Path.Combine(team, ProposalsFolder);
        if (!Directory.Exists(proposals) || IsLink(team) || IsLink(proposals))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(proposals, "*" + Suffix).Order(StringComparer.Ordinal)
            .Select(Load).OfType<Loaded>()
            .Where(loaded => loaded.Proposal.BelongsTo(teamSpaceId))
            .OrderBy(loaded => loaded.SubmittedAt)
            .Select(loaded => loaded.Proposal)];
    }

    public IReadOnlyList<TeamSpaceId> TeamSpaces()
    {
        if (!Directory.Exists(directory) || IsLink(directory))
        {
            return [];
        }

        return [.. Directory.EnumerateDirectories(directory).Order(StringComparer.Ordinal)
            .Where(team => !IsLink(team) && HoldsProposals(team))
            .Select(TeamSpaceOf).OfType<TeamSpaceId>()];
    }

    /// <summary>
    /// Forgets the proposals of that team space first submitted strictly before <paramref name="oldestKept"/> (one submitted
    /// exactly then is kept). The submission time is the one stored with the document; a document that cannot be read
    /// expires by its last write time, as a proposal would, so that nothing unreadable stays for ever. A document another
    /// request saves again meanwhile is read again under its lock: only what is still expired goes.
    /// </summary>
    public void ForgetSubmittedBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept)
    {
        var team = Path.Combine(directory, teamSpaceId.Value);
        var proposals = Path.Combine(team, ProposalsFolder);
        if (!Directory.Exists(proposals) || IsLink(directory) || IsLink(team) || IsLink(proposals))
        {
            return;
        }

        foreach (var document in Directory.EnumerateFiles(proposals, "*" + Suffix).Order(StringComparer.Ordinal).ToList())
        {
            ForgetIfExpired(document, oldestKept);
        }
    }

    /// <summary>
    /// One document: a failure (lock not obtained in time, a file the system refuses, a link met) is reported to
    /// <c>skipped</c> and leaves the document for the next round, the next document is still tried.
    /// </summary>
    private void ForgetIfExpired(string document, DateTimeOffset oldestKept)
    {
        try
        {
            ForgetUnderLock(document, oldestKept);
        }
        catch (Exception failed) when (!IsFatal(failed))
        {
            skipped(Printable.Of($"Did not forget the proposal {document}: {failed.Message}"));
        }
    }

    private void ForgetUnderLock(string document, DateTimeOffset oldestKept)
    {
        if (!File.Exists(document) || IsLinked(document))
        {
            return; // gone already, or a link: no lock file is created for it
        }

        var inProcess = InProcessLocks.GetOrAdd(document, _ => new Lock());
        lock (inProcess)
        {
            using var exclusive = Exclusive(document + ".lock");
            if (SubmittedAt(document) is { } submitted && submitted < oldestKept)
            {
                File.Delete(document);
                // The lock file stays, and is never removed while held: a replica waiting on the old file and one creating
                // a new file of the same name would both think they hold the lock. The in-process entry can go: the lock
                // file is the mutual exclusion, this object only saves the wait; a thread already holding it still
                // contends on the lock file.
                InProcessLocks.TryRemove(document, out _);
            }
        }
    }

    /// <summary>
    /// When the document was first saved; its last write time when it is no proposal this store can read; none when it is
    /// gone or a link. Read under the lock of the document.
    /// </summary>
    private DateTimeOffset? SubmittedAt(string document)
    {
        if (!File.Exists(document) || IsLinked(document))
        {
            return null;
        }

        var stored = Parsed(document, Read(document));
        return stored is null ? File.GetLastWriteTimeUtc(document) : stored.Submitted();
    }

    /// <summary>The document, its proposals folder or its team folder is a link.</summary>
    private static bool IsLinked(string document)
    {
        var proposals = Path.GetDirectoryName(document)!;
        return IsLink(document) || IsLink(proposals) || IsLink(Path.GetDirectoryName(proposals)!);
    }

    private static bool HoldsProposals(string team)
    {
        var proposals = Path.Combine(team, ProposalsFolder);
        return Directory.Exists(proposals) && !IsLink(proposals);
    }

    private TeamSpaceId? TeamSpaceOf(string team)
    {
        var name = Path.GetFileName(team);
        if (TeamSpaceId.IsTeamSpace(name))
        {
            return new TeamSpaceId(name);
        }

        skipped(Printable.Of($"Skipped {team}, which names no team space"));
        return null;
    }

    private Loaded? Load(string document)
    {
        var content = Read(document);
        var stored = Parsed(document, content);
        var proposal = Rebuilt(document, stored);
        if (proposal is null)
        {
            return null;
        }

        LoadedFrom.AddOrUpdate(proposal, Digest(content!));
        return new Loaded(proposal, stored!.Submitted());
    }

    private Domain.Proposal.Proposal? Rebuilt(string document, StoredProposal? stored)
    {
        try
        {
            return stored?.Proposal();
        }
        catch (Exception unreadable) when (!IsFatal(unreadable))
        {
            skipped($"Skipped the unreadable proposal {document}: {unreadable.Message}");
            return null;
        }
    }

    private StoredProposal? Parsed(string document, byte[]? content)
    {
        if (content is null)
        {
            return null;
        }

        try
        {
            var stored = JsonSerializer.Deserialize(content, Json.StoredProposal);
            _ = stored?.Submitted();
            return stored;
        }
        catch (Exception unreadable) when (!IsFatal(unreadable))
        {
            skipped($"Skipped the unreadable proposal {document}: {unreadable.Message}");
            return null;
        }
    }

    /// <summary>The bytes of a regular document at most <see cref="MaximumDocumentBytes"/> long; null when absent, a link or too large.</summary>
    private byte[]? Read(string document)
    {
        if (!File.Exists(document) || IsLink(document) || IsLink(Path.GetDirectoryName(document)!)
            || IsLink(Path.GetDirectoryName(Path.GetDirectoryName(document)!)!))
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(document, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length > MaximumDocumentBytes)
            {
                skipped($"Skipped the proposal {document}: it is larger than {MaximumDocumentBytes} bytes");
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

    private static void Replace(string document, byte[] content)
    {
        var written = document + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(written, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }

            File.Move(written, document, overwrite: true);
        }
        finally
        {
            File.Delete(written);
        }
    }

    /// <summary>The exclusive lock the other replicas honour: a file nobody else may open meanwhile, locked by byte range too.</summary>
    /// <remarks>The wait between tries and the patience go through the store's <see cref="TimeProvider"/>.</remarks>
    private FileStream Exclusive(string lockFile)
    {
        var started = time.GetTimestamp();
        while (true)
        {
            RefuseLinks(lockFile); // again at each try: a folder may be swapped for a link while we wait
            var held = TryHold(lockFile);
            if (held is not null)
            {
                return held;
            }

            if (time.GetElapsedTime(started) >= lockPatience)
            {
                throw new IOException($"Could not lock {lockFile} within {lockPatience}: another replica holds it");
            }

            Task.Delay(LockRetry, time).GetAwaiter().GetResult();
        }
    }

    private static FileStream? TryHold(string lockFile)
    {
        FileStream? stream = null;
        try
        {
            stream = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            if (!OperatingSystem.IsMacOS())
            {
                stream.Lock(0, 1); // not supported on macOS, where the FileShare.None above (flock) is the lock
            }

            return stream;
        }
        catch (IOException)
        {
            stream?.Dispose();
            return null;
        }
    }

    private string DocumentOf(TeamSpaceId teamSpaceId, ProposalId id)
    {
        var name = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(id.Value))) + Suffix;
        return Path.Combine(directory, teamSpaceId.Value, ProposalsFolder, name);
    }

    /// <summary>Saving through a link could write outside the store: refused.</summary>
    private static void RefuseLinks(string document)
    {
        var proposals = Path.GetDirectoryName(document)!;
        if (IsLink(Path.GetDirectoryName(proposals)!) || IsLink(proposals) || IsLink(document))
        {
            throw new IOException("The proposal store refuses a link: " + document);
        }
    }

    private static bool IsFatal(Exception error) =>
        error is OutOfMemoryException or AccessViolationException;

    private static bool IsLink(string path) =>
        new FileInfo(path).LinkTarget is not null || new DirectoryInfo(path).LinkTarget is not null;

    private static string Digest(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));

    private sealed record Loaded(Domain.Proposal.Proposal Proposal, DateTimeOffset SubmittedAt);
}
