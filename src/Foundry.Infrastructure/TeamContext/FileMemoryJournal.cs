using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The memory journal of each team space (E4.2, PRD H1), beside the decision journal: one JSON object per line
/// (<c>field</c>, <c>value</c>, <c>verdict</c>, <c>proposal</c>, <c>author</c>, <c>at</c>), appended under an exclusive file
/// lock and read under a shared one (<see cref="JsonLinesJournal"/>), so that every replica shares it (§11 Audit). The
/// confirmations go to <c>&lt;directory&gt;/&lt;team space&gt;/memory.jsonl</c>, of which only the last <see cref="Tail"/>
/// bytes are read, whatever its size; the discards go to <c>memory-discards.jsonl</c>, never cut, so that a value discarded
/// for good is never proposed again: it holds at most <see cref="MostDiscards"/> bytes, a discard beyond them is refused
/// (<see cref="TeamMemoryFullException"/>) rather than another one forgotten, and of a file grown beyond them by hand only
/// the first <see cref="MostDiscards"/> bytes are read. A line it cannot read, or whose field or value is out of bounds, is
/// skipped and reported to <c>skipped</c>; unknown fields are ignored. A team space reads only its own files, never through
/// a link (§11 Isolation).
/// </summary>
public sealed class FileMemoryJournal : IMemoryJournalGateway
{
    internal const int Tail = 16 * 1024 * 1024;
    internal const int MostDiscards = 16 * 1024 * 1024;

    private readonly JsonLinesJournal confirmations;
    private readonly JsonLinesJournal discards;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="time">The clock each entry is stamped with.</param>
    /// <param name="skipped">Told why a line was skipped; a warning on the standard error by default.</param>
    public FileMemoryJournal(string directory, TimeProvider? time = null, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        confirmations = new JsonLinesJournal(directory, "memory.jsonl");
        discards = new JsonLinesJournal(directory, "memory-discards.jsonl");
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(entry);
        var line = LineOf(entry, author);
        if (entry.Verdict != MemoryVerdict.Discarded)
        {
            confirmations.Append(teamSpaceId, line);
            return;
        }

        if (!discards.Append(teamSpaceId, line, MostDiscards))
        {
            throw new TeamMemoryFullException(teamSpaceId);
        }
    }

    /// <summary>The async twin of <see cref="Record"/>: the same line, appended under the same locks without blocking.</summary>
    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(entry);
        var line = LineOf(entry, author);
        if (entry.Verdict != MemoryVerdict.Discarded)
        {
            await confirmations.AppendAsync(teamSpaceId, line, cancellationToken);
            return;
        }

        if (!await discards.AppendAsync(teamSpaceId, line, MostDiscards, cancellationToken))
        {
            throw new TeamMemoryFullException(teamSpaceId);
        }
    }

    public TeamMemory Memory(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var discarded = discards.ReadFirst(teamSpaceId, MostDiscards, lines => Entries(discards, teamSpaceId, lines));
        var confirmed = confirmations.ReadLast(teamSpaceId, Tail, lines => Entries(confirmations, teamSpaceId, lines));
        return new TeamMemory(new ValueList<MemoryEntry>([.. discarded, .. confirmed]));
    }

    /// <summary>The async twin of <see cref="Memory"/>: the same memory, the journal files read without blocking.</summary>
    public async ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var discarded = await discards.ReadFirstAsync(teamSpaceId, MostDiscards, lines => Entries(discards, teamSpaceId, lines), cancellationToken);
        var confirmed = await confirmations.ReadLastAsync(teamSpaceId, Tail, lines => Entries(confirmations, teamSpaceId, lines), cancellationToken);
        return new TeamMemory(new ValueList<MemoryEntry>([.. discarded, .. confirmed]));
    }

    private byte[] LineOf(MemoryEntry entry, string author) =>
        JsonSerializer.SerializeToUtf8Bytes(MemoryLine.Of(entry, author, time.GetUtcNow()), MemoryLineJson.Default.MemoryLine);

    private List<MemoryEntry> Entries(JsonLinesJournal journal, TeamSpaceId teamSpaceId, IEnumerable<string> lines) =>
        [.. lines.Select(line => Entry(journal, teamSpaceId, line)).OfType<MemoryEntry>()];

    private MemoryEntry? Entry(JsonLinesJournal journal, TeamSpaceId teamSpaceId, string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, MemoryLineJson.Default.MemoryLine)?.Entry()
                // Stryker disable once String : exception message, the line is skipped and the text only goes to the log
                ?? throw new FormatException("A field or a value out of the bounds of the memory");
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            skipped($"Skipped an unreadable line of the memory journal {journal.FileOf(teamSpaceId)}: {unreadable.Message}");
            return null;
        }
    }
}

/// <summary>One entry as a line of the journal file: <c>CONFIRMED</c> in a proposal or <c>DISCARDED</c>. Additions only.</summary>
internal sealed record MemoryLine(string? Field, string? Value, string? Verdict, string? Proposal = null, string? Author = null, string? At = null)
{
    private const string Confirmed = "CONFIRMED";
    private const string Discarded = "DISCARDED";

    internal static MemoryLine Of(MemoryEntry entry, string author, DateTimeOffset at) => new(
        entry.Value.Field.Name,
        entry.Value.Value.Text,
        entry.Verdict == MemoryVerdict.Discarded ? Discarded : Confirmed,
        entry.Proposal,
        author,
        StoreFiles.InstantText(at));

    /// <summary>The entry of this line; none when its field or value is out of the bounds of the memory.</summary>
    internal MemoryEntry? Entry()
    {
        var verdict = Verdict switch
        {
            Confirmed => MemoryVerdict.Confirmed,
            Discarded => MemoryVerdict.Discarded,
            // Stryker disable once String : exception message, the line is skipped and the text only goes to the log
            _ => throw new FormatException("Unknown memory verdict " + Verdict),
        };
        return LearnedValue.Named(Field, Value) is { } learned ? new MemoryEntry(learned, new MemoryMark(verdict, Proposal)) : null;
    }
}

/// <summary>The JSON of a journal line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(MemoryLine))]
internal sealed partial class MemoryLineJson : JsonSerializerContext;
