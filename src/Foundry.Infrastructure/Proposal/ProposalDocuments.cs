using Foundry.Application.Shared;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The JSON documents of the proposals the database modes keep one per row (<see cref="SqliteProposalStore"/>,
/// <see cref="PostgresProposalStore"/>), the very documents the file mode writes (<see cref="FileProposalStore"/>), so that
/// every mode reads the same. A proposal read is rebuilt on its own and remembers the digest of the document it was read
/// from; a save is refused with <see cref="ProposalChangedMeanwhileException"/> when the row changed or disappeared since,
/// keeps the first submission time of a proposal saved again and refuses a document longer than
/// <see cref="FileProposalStore.MaximumDocumentBytes"/>. A document that is not JSON or invalid reads as absent and is
/// reported to <c>skipped</c>. A team space reads only its own proposals (P-I4, §11 Isolation).
/// </summary>
internal sealed class ProposalDocuments
{
    // The digest of the document each proposal was loaded from, by identity: gone with the proposal.
    private static readonly ConditionalWeakTable<Domain.Proposal.Proposal, string> LoadedFrom = [];

    private readonly TimeProvider time;
    private readonly Action<string> skipped;

    /// <param name="time">The clock stamping the first save of a proposal.</param>
    /// <param name="skipped">Told why a document was skipped.</param>
    public ProposalDocuments(TimeProvider time, Action<string> skipped)
    {
        this.time = time;
        this.skipped = skipped;
    }

    /// <summary>
    /// The first submission time and the document to write over the row now kept: refused when the proposal was loaded
    /// from a row that changed or disappeared since, or when too long.
    /// </summary>
    public (DateTimeOffset SubmittedAt, string Document) WrittenOverUnchanged(Domain.Proposal.Proposal proposal, StoredProposal stored, string? current)
    {
        if (LoadedFrom.TryGetValue(proposal, out var loaded) && (current is null || Digest(current) != loaded))
        {
            throw new ProposalChangedMeanwhileException();
        }

        var submittedAt = (current is null ? null : Parsed(current))?.Submitted() ?? time.GetUtcNow();
        var document = JsonSerializer.Serialize(
            stored with { SubmittedAt = submittedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) },
            StoredProposalJson.Documents.StoredProposal);
        var length = Encoding.UTF8.GetByteCount(document);
        if (length > FileProposalStore.MaximumDocumentBytes)
        {
            // Stryker disable once String : exception message, read by no behaviour
            throw new InvalidOperationException(
                $"The proposal {stored.Id} is {length} bytes long once written: the store keeps at most {FileProposalStore.MaximumDocumentBytes} bytes a proposal");
        }

        return (submittedAt, document);
    }

    /// <summary>Remembers that the proposal is now the one of that document, written.</summary>
    public static void Kept(Domain.Proposal.Proposal proposal, string document) => LoadedFrom.AddOrUpdate(proposal, Digest(document));

    /// <summary>The proposal of that document when it is the one of that id in that team space.</summary>
    public Domain.Proposal.Proposal? Found(string? document, ProposalId id, TeamSpaceId teamSpaceId)
    {
        var proposal = Load(document)?.Proposal;
        return proposal is not null && proposal.IsIdentifiedBy(id, teamSpaceId) ? proposal : null;
    }

    /// <summary>The proposals of that team space among the documents, in the order of their first submission.</summary>
    public IReadOnlyList<Domain.Proposal.Proposal> Ordered(IEnumerable<string> documents, TeamSpaceId teamSpaceId) =>
        [.. documents.Select(Load).OfType<Loaded>()
            .Where(loaded => loaded.Proposal.BelongsTo(teamSpaceId))
            .OrderBy(loaded => loaded.SubmittedAt)
            .ThenBy(loaded => loaded.Name, StringComparer.Ordinal)
            .Select(loaded => loaded.Proposal)];

    private Loaded? Load(string? document)
    {
        var stored = document is null ? null : Parsed(document);
        if (stored is null)
        {
            return null;
        }

        try
        {
            var proposal = stored.Proposal();
            LoadedFrom.AddOrUpdate(proposal, Digest(document!));
            return new Loaded(proposal, stored.Submitted(), Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(stored.Id))));
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped an unreadable proposal of the database: " + unreadable.Message));
            return null;
        }
    }

    private StoredProposal? Parsed(string document)
    {
        try
        {
            var stored = JsonSerializer.Deserialize(document, StoredProposalJson.Documents.StoredProposal);
            _ = stored?.Submitted();
            return stored;
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped an unreadable proposal of the database: " + unreadable.Message));
            return null;
        }
    }

    private static string Digest(string document) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(document)));

    /// <summary>A proposal read, when it was first submitted and the name the file mode gives its document.</summary>
    private sealed record Loaded(Domain.Proposal.Proposal Proposal, DateTimeOffset SubmittedAt, string Name);
}
