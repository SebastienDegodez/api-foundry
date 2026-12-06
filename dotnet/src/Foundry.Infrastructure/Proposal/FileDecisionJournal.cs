using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The decision journal of each team space, kept on disk so that it survives a restart (E1.13, PRD §11 Audit): one JSON
/// object per line in <c>&lt;directory&gt;/&lt;team space&gt;/decisions.jsonl</c>, appended, never rewritten, in the
/// format the Java host wrote (a journal it kept reads on). Several replicas of this host may share the directory: an
/// append holds the file alone and a read shares it with other reads only, so lines never interleave. Its lock is not the
/// Java host's (<c>flock</c> against <c>fcntl</c> on Linux): the two hosts never write one directory at the same time. A line it cannot read (torn, or
/// written by a later version with a decision it does not know) is skipped and reported to <c>skipped</c>; unknown
/// fields are ignored. A team space reads only its own file (§11 Isolation).
/// </summary>
public sealed class FileDecisionJournal : IDecisionJournalGateway
{
    private const string FileName = "decisions.jsonl";
    private static readonly TimeSpan DefaultPatience = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(20);

    private readonly string directory;
    private readonly Action<string> skipped;
    private readonly TimeSpan patience;
    private readonly Lock inProcess = new();

    /// <param name="directory">The folder holding every team space.</param>
    /// <param name="skipped">Told why a line was skipped.</param>
    /// <param name="patience">How long an access waits for another replica holding the file (30 seconds).</param>
    public FileDecisionJournal(string directory, Action<string>? skipped = null, TimeSpan? patience = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = directory;
        this.skipped = skipped ?? (_ => { });
        this.patience = patience ?? DefaultPatience;
    }

    public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        var file = FileOf(teamSpaceId);
        var line = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(JournalLine.Of(decided), JournalLineJson.Lines.JournalLine) + "\n");
        lock (inProcess)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var stream = Patiently(() => new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
            if (EndsWithATornLine(stream))
            {
                // A process stopped mid-line: the decision recorded now starts a line of its own, so only the torn one is lost.
                stream.WriteByte((byte)'\n');
            }

            stream.Write(line);
            stream.Flush(flushToDisk: true);
        }
    }

    public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = FileOf(teamSpaceId);
        string content;
        lock (inProcess)
        {
            if (!File.Exists(file))
            {
                return [];
            }

            using var stream = Patiently(() => new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read));
            using var reader = new StreamReader(stream, Encoding.UTF8);
            content = reader.ReadToEnd();
        }

        return [.. content.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => Decided(file, line)).OfType<ProposalItemDecided>()];
    }

    /// <summary>Whether the last line lacks its line break; leaves the stream at its end.</summary>
    private static bool EndsWithATornLine(FileStream stream)
    {
        if (stream.Length == 0)
        {
            stream.Seek(0, SeekOrigin.End);
            return false;
        }

        stream.Seek(-1, SeekOrigin.End);
        return stream.ReadByte() != '\n';
    }

    private string FileOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, FileName);

    private ProposalItemDecided? Decided(string file, string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, JournalLineJson.Lines.JournalLine)?.Decided()
                ?? throw new JsonException("an empty line");
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            skipped($"an unreadable line of the decision journal {file}: {unreadable.Message}");
            return null;
        }
    }

    /// <summary>Opens the file, waiting while another replica holds it, up to the patience.</summary>
    private FileStream Patiently(Func<FileStream> open)
    {
        var deadline = DateTime.UtcNow + patience;
        while (true)
        {
            try
            {
                return open();
            }
            catch (IOException held) when (held is not FileNotFoundException and not DirectoryNotFoundException && DateTime.UtcNow < deadline)
            {
                Thread.Sleep(Pause);
            }
        }
    }
}

/// <summary>One decision as a line of the journal file, with the names and texts the Java host wrote. Additions only.</summary>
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

        throw new FormatException($"a decision this version does not know: {decision}");
    }
}

[JsonSerializable(typeof(JournalLine))]
internal sealed partial class JournalLineJson : JsonSerializerContext
{
    /// <summary>camelCase names, the text as it is (no <c>\uXXXX</c> for accents), as Jackson wrote the lines.</summary>
    public static JournalLineJson Lines { get; } = new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });
}
