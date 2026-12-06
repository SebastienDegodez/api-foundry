using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
/// <see cref="RepositoryUnitOfWork"/> makes it the unit of work of a command.
/// </summary>
public sealed class FileProposalStore : IProposalRepository
{
    /// <summary>The largest document read, in bytes: a larger file is not a proposal this store wrote.</summary>
    public const int MaximumDocumentBytes = 16 * 1024 * 1024;

    private const string ProposalsFolder = "proposals";
    private const string Suffix = ".json";
    private static readonly TimeSpan LockPatience = TimeSpan.FromSeconds(30);

    // One lock per document file for the whole process, so that two stores on one directory serialise too.
    private static readonly ConcurrentDictionary<string, Lock> InProcessLocks = new(StringComparer.Ordinal);

    private readonly string directory;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;

    // The digest of the document each proposal was loaded from, by identity: gone with the proposal.
    private readonly ConditionalWeakTable<Domain.Proposal.Proposal, string> loadedFrom = [];

    public FileProposalStore(string directory, TimeProvider? time = null, Action<string>? skipped = null)
    {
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
        loadedFrom.TryGetValue(proposal, out var loaded);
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
                StoredProposalJson.Default.StoredProposal);
            Replace(document, written);
            loadedFrom.AddOrUpdate(proposal, Digest(written));
        }
    }

    public IReadOnlyList<Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId)
    {
        var proposals = Path.Combine(directory, teamSpaceId.Value, ProposalsFolder);
        if (!Directory.Exists(proposals) || IsLink(proposals))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(proposals, "*" + Suffix).Order(StringComparer.Ordinal)
            .Select(Load).OfType<Loaded>()
            .Where(loaded => loaded.Proposal.BelongsTo(teamSpaceId))
            .OrderBy(loaded => loaded.SubmittedAt)
            .Select(loaded => loaded.Proposal)];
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

        loadedFrom.AddOrUpdate(proposal, Digest(content!));
        return new Loaded(proposal, stored!.Submitted());
    }

    private Domain.Proposal.Proposal? Rebuilt(string document, StoredProposal? stored)
    {
        try
        {
            return stored?.Proposal();
        }
        catch (Exception unreadable) when (unreadable is ArgumentException or InvalidOperationException or FormatException
            or PullRequestTitleMissingException or PullRequestTitleInvalidException or PullRequestBodyTooLongException)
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
            var stored = JsonSerializer.Deserialize(content, StoredProposalJson.Default.StoredProposal);
            _ = stored?.Submitted();
            return stored;
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException)
        {
            skipped($"Skipped the unreadable proposal {document}: {unreadable.Message}");
            return null;
        }
    }

    /// <summary>The bytes of a regular document at most <see cref="MaximumDocumentBytes"/> long; null when absent, a link or too large.</summary>
    private byte[]? Read(string document)
    {
        if (!File.Exists(document) || IsLink(document))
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

    /// <summary>The exclusive lock the other replicas honour: a file nobody else may open meanwhile.</summary>
    private static FileStream Exclusive(string lockFile)
    {
        var giveUp = DateTime.UtcNow + LockPatience;
        while (true)
        {
            try
            {
                return new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            }
            catch (IOException) when (DateTime.UtcNow < giveUp)
            {
                Thread.Sleep(5);
            }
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

    private static bool IsLink(string path) =>
        new FileInfo(path).LinkTarget is not null || new DirectoryInfo(path).LinkTarget is not null;

    private static string Digest(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));

    private sealed record Loaded(Domain.Proposal.Proposal Proposal, DateTimeOffset SubmittedAt);
}
