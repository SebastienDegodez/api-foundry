using Foundry.Application.Shared;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposals of every team space, kept on disk so that they survive a restart and every replica sharing the directory
/// serves the same ones (EP-008-S06, PRD §11 Scalability): one JSON document per proposal in
/// <c>&lt;directory&gt;/&lt;team space&gt;/proposals/&lt;SHA-256 of its id&gt;.json</c>, with the time it was first saved.
/// <para>
/// Every <see cref="FindAsync"/> reads the document and rebuilds a proposal of its own (never a shared live aggregate) and
/// remembers the digest of what it read. A <see cref="SaveAsync"/>, under a lock of that proposal (the gate of <see cref="StoreFiles.InProcess"/> in this
/// process, an exclusive <see cref="FileShare.None"/> lock file for the other replicas), refuses with
/// <see cref="ProposalChangedMeanwhileException"/> a proposal whose document changed or disappeared since it was loaded:
/// two requests on one proposal serialise and the later one is told, never silently overwriting the first. A proposal
/// never loaded (a submission) is written as it is. The next document is written beside the former and moved in place:
/// a reader sees the former or the next document whole, a crash while writing keeps the former. A document that is
/// oversized, not JSON, or invalid, or a link, reads as absent and is reported to <c>skipped</c>. A team space reads
/// only its own proposals (P-I4, §11 Isolation).
/// </para>
/// <see cref="ForgetSubmittedBeforeAsync"/> forgets, one proposal at a time under that same lock, the proposals first
/// submitted before a time (the retention, PRD §11 Données, H3): the document goes and its <c>.lock</c> file stays (a lock
/// file removed while held would let two replicas hold two files of one name), a failure on one document is reported to
/// <c>skipped</c> and the next is tried, a link is never followed nor removed, and nothing outside <c>&lt;directory&gt;/&lt;team space&gt;/proposals</c> is touched.
/// <see cref="RepositoryUnitOfWork"/> makes it the unit of work of a command.
/// </summary>
internal sealed class FileProposalStore : IProposalRepository, IKeptProposalsGateway
{
    /// <summary>The largest document read, in bytes: a larger file is not a proposal this store wrote.</summary>
    public const int MaximumDocumentBytes = 16 * 1024 * 1024;

    private const string ProposalsFolder = "proposals";
    private const string Suffix = ".json";
    private static readonly TimeSpan DefaultLockPatience = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan LockRetry = TimeSpan.FromMilliseconds(5);

    private static readonly StoredProposalJson Json = StoredProposalJson.Documents;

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

    public async ValueTask<Domain.Proposal.Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var proposal = (await LoadAsync(DocumentOf(teamSpaceId, id), cancellationToken).ConfigureAwait(false))?.Proposal;
        return proposal is not null && proposal.IsIdentifiedBy(id, teamSpaceId) ? proposal : null;
    }

    public async ValueTask SaveAsync(Domain.Proposal.Proposal proposal, CancellationToken cancellationToken)
    {
        var (stored, document, loaded) = Prepared(proposal);
        var gate = StoreFiles.InProcess(document);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var exclusive = await ExclusiveAsync(document + ".lock", cancellationToken).ConfigureAwait(false);
            var written = Written(stored, document, loaded, await ReadAsync(document, cancellationToken).ConfigureAwait(false));
            await StoreFiles.ReplaceAsync(document, written, cancellationToken).ConfigureAwait(false);
            LoadedFrom.AddOrUpdate(proposal, Digest(written));
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>What a save of the proposal starts from, for the synchronous and the asynchronous saves; the folder of its document exists.</summary>
    private (StoredProposal Stored, string Document, string? Loaded) Prepared(Domain.Proposal.Proposal proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var stored = StoredProposal.Of(proposal, DateTimeOffset.UnixEpoch);
        var document = DocumentOf(new TeamSpaceId(stored.TeamSpace), new ProposalId(stored.Id));
        LoadedFrom.TryGetValue(proposal, out var loaded);
        RefuseLinks(document);
        Directory.CreateDirectory(Path.GetDirectoryName(document)!);
        RefuseLinks(document);
        return (stored, document, loaded);
    }

    /// <summary>
    /// The next document, written over what is kept now (read under the lock): refused when the proposal was loaded from a
    /// document that changed or disappeared since, or when it is too long. The first submission time is kept.
    /// </summary>
    private byte[] Written(StoredProposal stored, string document, string? loaded, byte[]? current)
    {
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

        return written;
    }

    /// <summary>Forgets that proposal, whenever it was submitted, under the lock of its document.</summary>
    public async ValueTask RemoveAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await ForgetUnderLockAsync(DocumentOf(teamSpaceId, id), DateTimeOffset.MaxValue, cancellationToken).ConfigureAwait(false);

    public async ValueTask<IReadOnlyList<Domain.Proposal.Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var loaded = new List<Loaded>();
        foreach (var document in Documents(teamSpaceId))
        {
            if (await LoadAsync(document, cancellationToken).ConfigureAwait(false) is { } found)
            {
                loaded.Add(found);
            }
        }

        return Ordered(loaded, teamSpaceId);
    }

    private static IReadOnlyList<Domain.Proposal.Proposal> Ordered(IEnumerable<Loaded> loaded, TeamSpaceId teamSpaceId) =>
        [.. loaded.Where(entry => entry.Proposal.BelongsTo(teamSpaceId)).OrderBy(entry => entry.SubmittedAt).Select(entry => entry.Proposal)];

    /// <summary>The documents of the team space in ordinal order; none when its folder is missing or a link.</summary>
    private IReadOnlyList<string> Documents(TeamSpaceId teamSpaceId)
    {
        var team = Path.Combine(directory, teamSpaceId.Value);
        var proposals = Path.Combine(team, ProposalsFolder);
        if (!Directory.Exists(proposals) || IsLink(team) || IsLink(proposals))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(proposals, "*" + Suffix).Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Forgets the proposals of that team space first submitted strictly before <paramref name="oldestKept"/> (one submitted
    /// exactly then is kept). The submission time is the one stored with the document; a document that cannot be read
    /// expires by its last write time, as a proposal would, so that nothing unreadable stays for ever. A document another
    /// request saves again meanwhile is read again under its lock: only what is still expired goes.
    /// </summary>
    public async ValueTask ForgetSubmittedBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        foreach (var document in ExpirableDocuments(teamSpaceId))
        {
            await ForgetIfExpiredAsync(document, oldestKept, cancellationToken).ConfigureAwait(false);
        }
    }

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Directory.Exists(directory) || IsLink(directory))
        {
            return ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([]);
        }

        return ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([.. Directory.EnumerateDirectories(directory).Order(StringComparer.Ordinal)
            .Where(team => !IsLink(team) && HoldsProposals(team))
            .Select(TeamSpaceOf).OfType<TeamSpaceId>()]);
    }

    /// <summary>The documents of the team space a forget looks at, in ordinal order; none when its folders are missing or a link.</summary>
    private List<string> ExpirableDocuments(TeamSpaceId teamSpaceId)
    {
        var team = Path.Combine(directory, teamSpaceId.Value);
        var proposals = Path.Combine(team, ProposalsFolder);
        if (!Directory.Exists(proposals) || IsLink(directory) || IsLink(team) || IsLink(proposals))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(proposals, "*" + Suffix).Order(StringComparer.Ordinal)];
    }

    private async Task ForgetIfExpiredAsync(string document, DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        try
        {
            await ForgetUnderLockAsync(document, oldestKept, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception failed) when (!IsFatal(failed) && failed is not OperationCanceledException)
        {
            skipped(Printable.Of($"Did not forget the proposal {document}: {failed.Message}"));
        }
    }

    private async Task ForgetUnderLockAsync(string document, DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        if (!File.Exists(document) || IsLinked(document))
        {
            return; // gone already, or a link: no lock file is created for it
        }

        var gate = StoreFiles.InProcess(document);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var exclusive = await ExclusiveAsync(document + ".lock", cancellationToken).ConfigureAwait(false);
            if (await SubmittedAtAsync(document, cancellationToken).ConfigureAwait(false) is { } submitted && submitted < oldestKept)
            {
                AutomaticMergeFiles.Forget(AutomaticMergeFiles.DocumentBeside(document)); // it goes with its proposal (E4.3)
                File.Delete(document);
                StoreFiles.Forget(document);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The time the document was first submitted; none when it is unreadable.</summary>
    private async Task<DateTimeOffset?> SubmittedAtAsync(string document, CancellationToken cancellationToken)
    {
        if (!File.Exists(document) || IsLinked(document))
        {
            return null;
        }

        var stored = Parsed(document, await ReadAsync(document, cancellationToken).ConfigureAwait(false));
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

    private async Task<Loaded?> LoadAsync(string document, CancellationToken cancellationToken) =>
        Recalled(document, await ReadAsync(document, cancellationToken).ConfigureAwait(false));

    private Loaded? Recalled(string document, byte[]? content)
    {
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

    /// <summary>The bytes of the document, read without blocking the thread; none when it is absent or unreadable.</summary>
    private async Task<byte[]?> ReadAsync(string document, CancellationToken cancellationToken)
    {
        if (!IsReadable(document))
        {
            return null;
        }

        try
        {
            await using var stream = new FileStream(document, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 4096, useAsync: true);
            if (stream.Length > MaximumDocumentBytes)
            {
                skipped($"Skipped the proposal {document}: it is larger than {MaximumDocumentBytes} bytes");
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

    private static bool IsReadable(string document) =>
        File.Exists(document) && !IsLink(document) && !IsLink(Path.GetDirectoryName(document)!)
        && !IsLink(Path.GetDirectoryName(Path.GetDirectoryName(document)!)!);

    /// <summary>Holds the lock file: the wait between tries is an asynchronous delay that honours the token.</summary>
    private async Task<FileStream> ExclusiveAsync(string lockFile, CancellationToken cancellationToken)
    {
        var started = time.GetTimestamp();
        while (true)
        {
            RefuseLinks(lockFile);
            var held = TryHold(lockFile);
            if (held is not null)
            {
                return held;
            }

            if (time.GetElapsedTime(started) >= lockPatience)
            {
                throw new IOException($"Could not lock {lockFile} within {lockPatience}: another replica holds it");
            }

            await Task.Delay(LockRetry, time, cancellationToken).ConfigureAwait(false);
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
