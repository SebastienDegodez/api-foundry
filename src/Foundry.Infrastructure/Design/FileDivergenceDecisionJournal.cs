using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The divergence decisions of each team space (E2.10, PRD §11 Audit), one <c>divergence-decisions.jsonl</c> per team space
/// in its folder under <c>foundry.decisions.directory</c>, beside its proposals and their decisions: one JSON line per
/// decision, appended, never rewritten, with stable names, so that the journals already kept read on. A decision is checked
/// against what the file holds and appended in one step under an exclusive lock (<see cref="JsonLinesJournal"/>, waited for
/// while another replica holds it): two replicas deciding at once never keep a repeated decision twice. A line it cannot
/// read is skipped (and told), never fatal. A team space reads and writes only its own file, never through a link (§11
/// Isolation).
/// </summary>
public sealed class FileDivergenceDecisionJournal : IDivergenceDecisionJournalGateway
{
    private const string FileName = "divergence-decisions.jsonl";

    private readonly JsonLinesJournal journal;
    private readonly Action<string> skipped;
    private readonly JsonTypeInfo<DivergenceLine> lineJson = DivergenceLineJson.Lines.DivergenceLine;

    /// <param name="directory">The folder holding every team space.</param>
    /// <param name="skipped">Told why a line was skipped.</param>
    /// <param name="patience">How long an access waits for another replica holding the file (30 seconds).</param>
    public FileDivergenceDecisionJournal(string directory, Action<string>? skipped = null, TimeSpan? patience = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        journal = new JsonLinesJournal(directory, FileName, patience);
        this.skipped = skipped ?? (_ => { });
    }

    public bool Record(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        ArgumentNullException.ThrowIfNull(admits);
        return journal.Append(teamSpaceId, JsonSerializer.SerializeToUtf8Bytes(DivergenceLine.Of(decided), lineJson),
            lines => admits(Decided(teamSpaceId, lines, limit)));
    }

    public IReadOnlyList<DivergenceDecided> Decisions(TeamSpaceId teamSpaceId, int limit)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return journal.Read(teamSpaceId, lines => Decided(teamSpaceId, lines, limit));
    }

    public async ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        ArgumentNullException.ThrowIfNull(admits);
        return await journal.AppendAsync(teamSpaceId, JsonSerializer.SerializeToUtf8Bytes(DivergenceLine.Of(decided), lineJson),
            lines => admits(Decided(teamSpaceId, lines, limit)), cancellationToken);
    }

    public async ValueTask<IReadOnlyList<DivergenceDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return await journal.ReadAsync(teamSpaceId, lines => Decided(teamSpaceId, lines, limit), cancellationToken);
    }

    /// <summary>The decisions of the lines, those it cannot read left out, at most the limit first: no line is read past it.</summary>
    private List<DivergenceDecided> Decided(TeamSpaceId teamSpaceId, IEnumerable<string> lines, int limit) =>
        [.. lines.Select(line => Decided(teamSpaceId, line)).OfType<DivergenceDecided>().Take(limit)];

    private DivergenceDecided? Decided(TeamSpaceId teamSpaceId, string line)
    {
        try
        {
            // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
            return JsonSerializer.Deserialize(line, lineJson)?.Decided()
                ?? throw new JsonException("an empty line");
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
            skipped($"an unreadable line of the divergence decisions journal {journal.FileOf(teamSpaceId)}: {unreadable.GetType().Name}");
            return null;
        }
    }
}

/// <summary>One divergence decision as a line of the journal file. Additions only.</summary>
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
        // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
        var location = Enum.GetValues<DivergenceLocation>().Where(known => known.Identifier() == Location).Select(known => (DivergenceLocation?)known).FirstOrDefault()
            ?? throw new FormatException("Unknown location");
        // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
        var rule = DivergenceRule.Values.FirstOrDefault(known => known.Identifier() == Rule) ?? throw new FormatException("Unknown rule");
        // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
        var choice = (Choice is null ? null : DivergenceChoiceExtensions.Named(Choice)) ?? throw new FormatException("Unknown choice");
        // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
        return new DivergenceDecided(
            new DivergenceVerdict(
                new DivergenceSubject(
                    ApiIdentity.Of(Required(Api), Required(Version)),
                    new DivergencePoint(new OperationKey(Required(Operation)),
                        new DivergenceKey(new DivergencePlace(Required(Part), new DivergenceField(location, new FieldPath(new ValueList<string>(Field ?? throw new FormatException("No field"))))), rule))),
                choice),
            new DivergenceStamp(new Decider(Required(Decider)), DateTimeOffset.Parse(Required(DecidedAt), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal)));
    }

    // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
    private static string Required(string? value) => value ?? throw new FormatException("A missing field");
}

[JsonSerializable(typeof(DivergenceLine))]
internal sealed partial class DivergenceLineJson : JsonSerializerContext
{
    /// <summary>
    /// camelCase names, the text as it is (no <c>\uXXXX</c> for accents). Built at each read, so that no value is fixed in a
    /// static initializer: a journal keeps the one it built.
    /// </summary>
    public static DivergenceLineJson Lines => new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });
}
