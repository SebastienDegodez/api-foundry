using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The contract changes journal of each team space, kept on disk so that it survives a restart (E1.13, PRD §11 Audit):
/// one JSON object per line in <c>&lt;directory&gt;/&lt;team space&gt;/contract-changes.jsonl</c>, appended, never
/// rewritten, under an exclusive lock for an append and a shared one for a read (<see cref="JsonLinesJournal"/>). A line it
/// cannot read (torn, or written by a later version) is skipped and reported to <c>skipped</c>; unknown fields are ignored.
/// A team space reads only its own file (§11 Isolation).
/// </summary>
public sealed class FileContractChangeJournal : IContractChangeJournalGateway
{
    private const string FileName = "contract-changes.jsonl";

    private readonly JsonLinesJournal journal;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a line was skipped; a warning on the standard error by default.</param>
    public FileContractChangeJournal(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        journal = new JsonLinesJournal(directory, FileName);
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(delivered);
        journal.Append(teamSpaceId, LineOf(delivered));
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(delivered);
        await journal.AppendAsync(teamSpaceId, LineOf(delivered), cancellationToken);
    }

    public IReadOnlyList<ContractChangeDelivered> Deliveries(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return DeliveredLines(teamSpaceId, journal.Lines(teamSpaceId));
    }

    public async ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return await journal.ReadAsync(teamSpaceId, lines => DeliveredLines(teamSpaceId, lines), cancellationToken);
    }

    /// <summary>The line the journal appends for the delivery: the same bytes for the synchronous and the asynchronous paths.</summary>
    private static byte[] LineOf(ContractChangeDelivered delivered) =>
        JsonSerializer.SerializeToUtf8Bytes(ContractChangeLine.Of(delivered), ContractChangeLineJson.Default.ContractChangeLine);

    /// <summary>The deliveries of the lines, those it cannot read left out, in the order they were kept.</summary>
    private List<ContractChangeDelivered> DeliveredLines(TeamSpaceId teamSpaceId, IEnumerable<string> lines) =>
        [.. lines.Select(line => Delivered(teamSpaceId, line)).OfType<ContractChangeDelivered>()];

    private ContractChangeDelivered? Delivered(TeamSpaceId teamSpaceId, string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, ContractChangeLineJson.Default.ContractChangeLine)?.Delivered();
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
            skipped($"Skipped an unreadable line of the contract changes journal {journal.FileOf(teamSpaceId)}: {unreadable.Message}");
            return null;
        }
    }
}

/// <summary>One delivery as a line of the journal file. Additions only.</summary>
internal sealed record ContractChangeLine(string Change, string File, string Address, string Reviewer, string DeliveredAt)
{
    internal static ContractChangeLine Of(ContractChangeDelivered delivered) => new(
        delivered.Changed.Change.Text(), delivered.Changed.File.Value, delivered.Delivered.Address.Value,
        delivered.Delivered.Stamp.Reviewer.Name, StoreFiles.InstantText(delivered.Delivered.Stamp.DecidedAt));

    internal ContractChangeDelivered Delivered() => new(
        new ChangedContract(ContractChanges.WithText(Change), new DocumentPath(File)),
        new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(Address),
            new DecisionStamp(new Reviewer(Reviewer), StoreFiles.Instant(DeliveredAt))));
}

/// <summary>The JSON of a journal line, generated at build time (Native AOT, no reflection): camel-case names, every field required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(ContractChangeLine))]
internal sealed partial class ContractChangeLineJson : JsonSerializerContext;
