using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The decision journal of each team space, kept on disk so that it survives a restart (E1.13, PRD §11 Audit): one JSON
/// object per line in <c>&lt;directory&gt;/&lt;team space&gt;/decisions.jsonl</c>, appended, never rewritten, in a
/// stable format (a journal already kept reads on), under an exclusive lock for an append and a shared one for a read
/// (<see cref="JsonLinesJournal"/>). Its lock is a <c>flock</c>, which an <c>fcntl</c> lock does not exclude on Linux:
/// no other runtime writes the directory at the same time. A line it cannot read (torn, or written by a later version
/// with a decision it does not know) is skipped and reported to <c>skipped</c>; unknown fields are ignored. A team space
/// reads and writes only its own file, never through a link (§11 Isolation).
/// </summary>
public sealed class FileDecisionJournal : IDecisionJournalGateway
{
    private const string FileName = "decisions.jsonl";

    private readonly JsonLinesJournal journal;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder holding every team space.</param>
    /// <param name="skipped">Told why a line was skipped.</param>
    /// <param name="patience">How long an access waits for another replica holding the file (30 seconds).</param>
    public FileDecisionJournal(string directory, Action<string>? skipped = null, TimeSpan? patience = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        journal = new JsonLinesJournal(directory, FileName, patience);
        this.skipped = skipped ?? (_ => { });
    }

    public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        journal.Append(teamSpaceId, LineOf(decided));
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        await journal.AppendAsync(teamSpaceId, LineOf(decided), cancellationToken);
    }

    public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return DecidedLines(teamSpaceId, journal.Lines(teamSpaceId));
    }

    public async ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return await journal.ReadAsync(teamSpaceId, lines => DecidedLines(teamSpaceId, lines), cancellationToken);
    }

    /// <summary>The line the journal appends for the decision: the same bytes for the synchronous and the asynchronous paths.</summary>
    private static byte[] LineOf(ProposalItemDecided decided) =>
        JsonSerializer.SerializeToUtf8Bytes(JournalLine.Of(decided), JournalLineJson.Lines.JournalLine);

    /// <summary>The decisions of the lines, those it cannot read left out, in the order they were kept.</summary>
    private List<ProposalItemDecided> DecidedLines(TeamSpaceId teamSpaceId, IEnumerable<string> lines) =>
        [.. lines.Select(line => Decided(teamSpaceId, line)).OfType<ProposalItemDecided>()];

    private ProposalItemDecided? Decided(TeamSpaceId teamSpaceId, string line)
    {
        try
        {
            // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
            return JsonSerializer.Deserialize(line, JournalLineJson.Lines.JournalLine)?.Decided()
                ?? throw new JsonException("an empty line");
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
            skipped($"an unreadable line of the decision journal {journal.FileOf(teamSpaceId)}: {unreadable.Message}");
            return null;
        }
    }
}

/// <summary>One decision as a line of the journal file, with stable names and texts. Additions only.</summary>
internal sealed record JournalLine(string ProposalId, string Operation, string ItemName, string Decision, string Reason, string Reviewer, string DecidedAt)
{
    public static JournalLine Of(ProposalItemDecided decided)
    {
        var item = decided.Item;
        var ruling = decided.Ruling;
        return new JournalLine(item.ProposalId.Value, item.Key.Operation.Value, item.Key.ItemName.Value,
            DecisionName(ruling.Verdict.Decision), ruling.Verdict.Reason.Text, ruling.Stamp.Reviewer.Name,
            ruling.Stamp.DecidedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture));
    }

    // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
    public ProposalItemDecided Decided() => Required(ProposalId, Operation, ItemName) ? new(
        new DecidedItem(new ProposalId(ProposalId), new ReviewItemKey(new OperationKey(Operation), new ItemName(ItemName))),
        new Ruling(new Verdict(KindOf(Decision), new DecisionReason(Reason)),
            new DecisionStamp(new Reviewer(Reviewer), DateTimeOffset.Parse(DecidedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal))))
        : throw new FormatException("a decision without its proposal, operation or item");

    private static bool Required(params string?[] values) => values.All(value => !string.IsNullOrEmpty(value));

    /// <summary>The verdict as the file names it: <c>AUTOMATICALLY_ACCEPTED</c> for <see cref="VerdictKind.AutomaticallyAccepted"/>.</summary>
    private static string DecisionName(VerdictKind kind)
    {
        var name = kind.ToString();
        var text = new StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            if (index > 0 && char.IsUpper(name[index]))
            {
                text.Append('_');
            }

            text.Append(char.ToUpperInvariant(name[index]));
        }

        return text.ToString();
    }

    private static VerdictKind KindOf(string decision)
    {
        foreach (var kind in Enum.GetValues<VerdictKind>())
        {
            if (DecisionName(kind) == decision)
            {
                return kind;
            }
        }

        // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
        throw new FormatException($"a decision this version does not know: {decision}");
    }
}

/// <summary>The JSON of a journal line, generated at build time (Native AOT, no reflection).</summary>
[JsonSerializable(typeof(JournalLine))]
internal sealed partial class JournalLineJson : JsonSerializerContext
{
    /// <summary>camelCase names, the text as it is (no <c>\uXXXX</c> for accents).</summary>
    public static JournalLineJson Lines { get; } = new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });
}
