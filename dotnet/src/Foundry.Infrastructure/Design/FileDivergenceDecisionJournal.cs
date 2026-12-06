using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The divergence decisions of each team space (E2.10, PRD §11 Audit), one <c>divergence-decisions.jsonl</c> per team space
/// in its folder under <c>foundry.decisions.directory</c>, beside its proposals and their decisions: one JSON line per
/// decision, appended, never rewritten, with the names the Java host wrote (<c>FileDivergenceDecisionJournal</c>), so that
/// the journals it kept read on. A decision is checked against what the file holds and appended in one step under
/// <see cref="FileShare.None"/> (a <c>flock</c> on Linux, waited for while another replica holds it): two replicas
/// deciding at once never keep a repeated decision twice. A line it cannot read is skipped (and told), never fatal.
/// </summary>
public sealed class FileDivergenceDecisionJournal : IDivergenceDecisionJournalGateway
{
    private const string FileName = "divergence-decisions.jsonl";
    private static readonly TimeSpan DefaultPatience = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(20);

    private readonly string directory;
    private readonly Action<string> skipped;
    private readonly TimeSpan patience;
    private readonly Lock inProcess = new();

    /// <param name="directory">The folder holding every team space.</param>
    /// <param name="skipped">Told why a line was skipped.</param>
    /// <param name="patience">How long an access waits for another replica holding the file (30 seconds).</param>
    public FileDivergenceDecisionJournal(string directory, Action<string>? skipped = null, TimeSpan? patience = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = directory;
        this.skipped = skipped ?? (_ => { });
        this.patience = patience ?? DefaultPatience;
    }

    public bool Record(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        ArgumentNullException.ThrowIfNull(admits);
        var file = FileOf(teamSpaceId);
        var line = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(DivergenceLine.Of(decided), DivergenceLineJson.Lines.DivergenceLine) + "\n");
        lock (inProcess)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var stream = Patiently(() => new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
            if (!admits(Read(stream, file, limit)))
            {
                return false;
            }

            if (stream.Length > 0)
            {
                stream.Seek(-1, SeekOrigin.End);
                if (stream.ReadByte() != '\n')
                {
                    // A process stopped mid-line: the decision recorded now starts a line of its own.
                    stream.WriteByte((byte)'\n');
                }
            }

            stream.Seek(0, SeekOrigin.End);
            stream.Write(line);
            stream.Flush(flushToDisk: true);
            return true;
        }
    }

    public IReadOnlyList<DivergenceDecided> Decisions(TeamSpaceId teamSpaceId, int limit)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = FileOf(teamSpaceId);
        lock (inProcess)
        {
            if (!File.Exists(file))
            {
                return [];
            }

            using var stream = Patiently(() => new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read));
            return Read(stream, file, limit);
        }
    }

    /// <summary>The decisions of the file from its start, the lines it cannot read left out, at most the limit first.</summary>
    private List<DivergenceDecided> Read(FileStream stream, string file, int limit)
    {
        stream.Seek(0, SeekOrigin.Begin);
        var reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        var decisions = new List<DivergenceDecided>();
        // The read is its own statement: assigned inside the loop condition, a mutated `||` leaves `line` unassigned and
        // Stryker's safe mode then drops every mutant of the method.
        while (decisions.Count < limit)
        {
            var line = reader.ReadLine();
            if (line is null)
            {
                break;
            }

            if (!string.IsNullOrWhiteSpace(line) && Decided(file, line) is { } decided)
            {
                decisions.Add(decided);
            }
        }

        return decisions;
    }

    private string FileOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, FileName);

    private DivergenceDecided? Decided(string file, string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, DivergenceLineJson.Lines.DivergenceLine)?.Decided()
                ?? throw new JsonException("an empty line");
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            skipped($"an unreadable line of the divergence decisions journal {file}: {unreadable.GetType().Name}");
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

/// <summary>One divergence decision as a line of the journal file, with the names and texts the Java host wrote. Additions only.</summary>
internal sealed record DivergenceLine(
    string? Api,
    string? Version,
    string? Operation,
    string? Part,
    string? Location,
    IReadOnlyList<string>? Field,
    string? Rule,
    string? Choice,
    string? Decider,
    string? DecidedAt)
{
    public static DivergenceLine Of(DivergenceDecided decided)
    {
        var subject = decided.Verdict.Subject;
        var key = subject.Point.Key;
        return new DivergenceLine(subject.Api.Name.Value, subject.Api.Version.Value, subject.Point.Operation.Value, key.Place.Part,
            key.Place.Field.Location.Identifier(), [.. key.Place.Field.Names.Names], key.Rule.Identifier(), decided.Verdict.Choice.Identifier(),
            decided.Stamp.Decider.Name,
            decided.Stamp.DecidedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture));
    }

    public DivergenceDecided Decided()
    {
        var location = Enum.GetValues<DivergenceLocation>().Where(known => known.Identifier() == Location).Select(known => (DivergenceLocation?)known).FirstOrDefault()
            ?? throw new FormatException("Unknown location");
        var rule = DivergenceRule.Values.FirstOrDefault(known => known.Identifier() == Rule) ?? throw new FormatException("Unknown rule");
        var choice = (Choice is null ? null : DivergenceChoiceExtensions.Named(Choice)) ?? throw new FormatException("Unknown choice");
        return new DivergenceDecided(
            new DivergenceVerdict(
                new DivergenceSubject(
                    ApiIdentity.Of(Required(Api), Required(Version)),
                    new DivergencePoint(new OperationKey(Required(Operation)),
                        new DivergenceKey(new DivergencePlace(Required(Part), new DivergenceField(location, new FieldPath(new ValueList<string>(Field ?? throw new FormatException("No field"))))), rule))),
                choice),
            new DivergenceStamp(new Decider(Required(Decider)), DateTimeOffset.Parse(Required(DecidedAt), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal)));
    }

    private static string Required(string? value) => value ?? throw new FormatException("A missing field");
}

[JsonSerializable(typeof(DivergenceLine))]
internal sealed partial class DivergenceLineJson : JsonSerializerContext
{
    /// <summary>camelCase names, the text as it is (no <c>\uXXXX</c> for accents), as Jackson wrote the lines.</summary>
    public static DivergenceLineJson Lines { get; } = new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });
}
