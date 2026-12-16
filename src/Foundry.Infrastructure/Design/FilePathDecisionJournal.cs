using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The path decisions of each team space, kept on disk so that they survive a restart and apply to every later call
/// (E2.12, PRD §11 Audit): one JSON object per line in <c>&lt;directory&gt;/&lt;team space&gt;/path-decisions.jsonl</c>,
/// appended, never rewritten, under an exclusive lock for an append and a shared one for a read
/// (<see cref="JsonLinesJournal"/>: a line torn by a crash is closed before the next append, a byte that is not UTF-8 is
/// replaced). A line it cannot read (torn, or a decision a later version wrote) is skipped and reported to
/// <c>skipped</c>; unknown fields are ignored. A team space reads only its own file (§11 Isolation). Patterns are kept as
/// text: read back, their names are a person's.
/// </summary>
internal sealed class FilePathDecisionJournal : IPathDecisionJournalGateway
{
    private const string FileName = "path-decisions.jsonl";

    private readonly JsonLinesJournal journal;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a line was skipped; a warning on the standard error by default.</param>
    public FilePathDecisionJournal(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        journal = new JsonLinesJournal(directory, FileName);
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, PathPatternDecided decided, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        await journal.AppendAsync(teamSpaceId, LineOf(decided), cancellationToken);
    }

    public async ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return await journal.ReadAsync(teamSpaceId, lines => DecidedLines(teamSpaceId, lines), cancellationToken);
    }

    /// <summary>The line the journal appends for the decision: the bytes the journal appends.</summary>
    private static byte[] LineOf(PathPatternDecided decided) =>
        JsonSerializer.SerializeToUtf8Bytes(PathDecisionLine.Of(decided), PathDecisionLineJson.Default.PathDecisionLine);

    /// <summary>The decisions of the lines, those it cannot read left out, in the order they were kept.</summary>
    private List<PathPatternDecided> DecidedLines(TeamSpaceId teamSpaceId, IEnumerable<string> lines) =>
        [.. lines.Select(line => Decided(teamSpaceId, line)).OfType<PathPatternDecided>()];

    private PathPatternDecided? Decided(TeamSpaceId teamSpaceId, string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, PathDecisionLineJson.Default.PathDecisionLine)?.Decided();
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
            skipped($"Skipped an unreadable line of the path decisions journal {journal.FileOf(teamSpaceId)}: {unreadable.Message}");
            return null;
        }
    }
}

/// <summary>One decision as a line of the journal file: <c>CONFIRMED</c> a pattern, or <c>CORRECTED</c> a pattern into another. Additions only.</summary>
internal sealed record PathDecisionLine(string Decision, string Pattern, string Decider, string DecidedAt, string? Corrected = null)
{
    private const string Confirmed = "CONFIRMED";
    private const string Correction = "CORRECTED";

    /// <summary>The line of the decision, as a row of a database keeps it: typed, as Dapper.AOT does not see the JSON source generator's types.</summary>
    internal static string TextOf(PathPatternDecided decided) => JsonSerializer.Serialize(Of(decided), PathDecisionLineJson.Default.PathDecisionLine);

    /// <summary>The decision a line keeps; it throws when the line cannot be read.</summary>
    internal static PathPatternDecided? DecidedOf(string line) => JsonSerializer.Deserialize(line, PathDecisionLineJson.Default.PathDecisionLine)?.Decided();

    internal static PathDecisionLine Of(PathPatternDecided decided)
    {
        var decider = decided.Stamp.Decider.Name;
        var at = StoreFiles.InstantText(decided.Stamp.DecidedAt);
        return decided.Decision switch
        {
            PathConfirmation confirmation => new(Confirmed, confirmation.Pattern.Text(), decider, at),
            PathCorrection correction => new(Correction, correction.Proposed.Text(), decider, at, correction.Corrected.Text()),
            // Stryker disable once String : exception message of a decision no caller can make (Sebastien, 2026-12-06)
            _ => throw new ArgumentException("Unknown path decision " + decided.Decision.GetType().Name, nameof(decided)),
        };
    }

    internal PathPatternDecided Decided() =>
        new(PathDecision(), new PathDecisionStamp(new Decider(Decider), StoreFiles.Instant(DecidedAt)));

    private IPathDecision PathDecision() => Decision switch
    {
        Confirmed => new PathConfirmation(Parsed(Pattern)),
        // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
        Correction => new PathCorrection(Parsed(Pattern), Parsed(Corrected ?? throw new FormatException("A correction names the corrected pattern"))),
        // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
        _ => throw new FormatException("Unknown path decision " + Decision),
    };

    private static PathPattern Parsed(string text) => PathPattern.Parse(text, NamingOrigin.Person());
}

/// <summary>The JSON of a journal line, generated at build time (Native AOT, no reflection): camel-case names, nulls left out.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(PathDecisionLine))]
internal sealed partial class PathDecisionLineJson : JsonSerializerContext;
