using Foundry.Application.Shared;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The JSON documents of the contracts proposed from the traffic the database modes keep one per row
/// (<see cref="SqliteProposedContractStore"/>, <see cref="PostgresProposedContractStore"/>), the very documents the file mode
/// writes (<see cref="FileProposedContractStore"/>), structure only, never a value of the traffic (NFR-02), so that every
/// mode reads the same. The id is the SHA-256 of the contract's document (any other id names none); a contract read is
/// rebuilt on its own and remembers the digest of the document it was read from; a contract never found is written only
/// where no row of its id is kept (never overwriting it), a found one only over the very document it was found from, else
/// refused with <see cref="ProposalChangedMeanwhileException"/>; a document longer than
/// <see cref="FileProposedContractStore.MaximumDocumentBytes"/> once written is refused. A document that is not JSON or
/// invalid reads as absent and is reported to <c>skipped</c>. A team space reads only its own contracts (P-I4, §11 Isolation).
/// </summary>
internal sealed class ProposedContractDocuments
{
    // The digest of the document each contract was found from, by identity: gone with the contract.
    private static readonly ConditionalWeakTable<ProposedContract, string> LoadedFrom = [];

    private readonly Action<string> skipped;

    /// <param name="skipped">Told why a document was skipped.</param>
    public ProposedContractDocuments(Action<string> skipped)
    {
        this.skipped = skipped;
    }

    /// <summary>The contract as it is stored and the document written for it, refused when its id is no digest or it is too long.</summary>
    public static (StoredProposedContract Stored, string Document) Written(ProposedContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        var stored = StoredProposedContract.Of(contract);
        if (!FileProposedContractStore.IsDigest(stored.Id))
        {
            // Stryker disable once String : exception message, read by no behaviour
            throw new ArgumentException("A proposed contract is identified by the SHA-256 of its document, not " + stored.Id, nameof(contract));
        }

        var document = JsonSerializer.Serialize(stored, StoredProposedContractJson.Documents.StoredProposedContract);
        var length = Encoding.UTF8.GetByteCount(document);
        if (length > FileProposedContractStore.MaximumDocumentBytes)
        {
            // Stryker disable once String : exception message, read by no behaviour
            throw new InvalidOperationException(
                $"The proposed contract {stored.Id} is {length} bytes long once written: the store keeps at most {FileProposedContractStore.MaximumDocumentBytes} bytes a contract");
        }

        return (stored, document);
    }

    /// <summary>
    /// Whether the contract may be written over what the row holds now: a contract never found only where no row is (an
    /// equal one kept meanwhile stays as it is); a found one only over the very document it was found from.
    /// </summary>
    public static bool MayWriteOver(ProposedContract contract, string? current)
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

    /// <summary>Remembers that the contract is now the one of that document, written.</summary>
    public static void Kept(ProposedContract contract, string document) => LoadedFrom.AddOrUpdate(contract, Digest(document));

    /// <summary>The contract of that document when it is the one of that id in that team space.</summary>
    public ProposedContract? Found(string? document, ProposedContractId id, TeamSpaceId teamSpaceId)
    {
        var contract = Load(document);
        return contract is not null && contract.IsIdentifiedBy(id, teamSpaceId) ? contract : null;
    }

    /// <summary>The contracts of that team space among the documents, in their order.</summary>
    public IReadOnlyList<ProposedContract> Recalled(IEnumerable<string> documents, TeamSpaceId teamSpaceId) =>
        [.. documents.Select(Load).OfType<ProposedContract>().Where(contract => contract.BelongsTo(teamSpaceId))];

    private ProposedContract? Load(string? document)
    {
        if (document is null)
        {
            return null;
        }

        try
        {
            var contract = (JsonSerializer.Deserialize(document, StoredProposedContractJson.Documents.StoredProposedContract)
                ?? throw new JsonException("an empty document")).Contract();
            LoadedFrom.AddOrUpdate(contract, Digest(document));
            return contract;
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped an unreadable proposed contract of the database: " + unreadable.Message));
            return null;
        }
    }

    private static string Digest(string document) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(document)));
}
