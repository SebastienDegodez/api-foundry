using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The AI calls of each team space, kept on disk (PRD §11 Audit, §11 Isolation): one JSON object per line in
/// <c>&lt;directory&gt;/&lt;team space&gt;/ai-calls.jsonl</c>, stamped with the time it is kept (the <see cref="TimeProvider"/>),
/// appended under an exclusive file lock (several replicas share the directory; the stores' <see cref="StoreFiles"/>). Bounded:
/// an append that finds the file beyond <see cref="LargestFile"/> bytes first makes it <c>ai-calls.previous.jsonl</c>,
/// dropping the one before, so a team space keeps at most twice that; a call's input is cut at <see cref="LongestInput"/>
/// characters, its model at <see cref="LongestName"/> and its skill at <see cref="LongestSkill"/>; each line names why the
/// call was made (E1.7), a line written before that counting as a call about unwritten gaps. Read under a shared lock, a
/// line at a time (a line beyond <see cref="LongestLine"/> bytes is no call) and handed over at once, so that reading
/// holds no more than one call: a previous file last written before the time asked is not opened, and a line kept before
/// it is not parsed; a line it cannot read is skipped and reported to <c>skipped</c>. Within this process, each team
/// space's journal is written or read by one thread at a time, other team spaces never waiting. A call that cannot be
/// appended, or a journal that cannot be read (a link, a folder where a file should be, a file denied), is reported and
/// answered false, never an error. A team space reads only its own files (a link is refused); the team spaces with a
/// journal are the folders of the directory named as a team space, at most <see cref="Spaces"/>.
/// </summary>
public sealed class FileAiUsageJournal : IAiUsageJournalGateway
{
    internal const string FileName = "ai-calls.jsonl";
    internal const string PreviousName = "ai-calls.previous.jsonl";
    internal const long LargestFile = 4L * 1024 * 1024;
    internal const int LongestInput = 2000;
    internal const int LongestName = 64;

    /// <summary>The skills sent with a call, <c>&lt;name&gt;@&lt;commit&gt;</c> each (E4.1).</summary>
    internal const int LongestSkill = 512;

    internal const int Spaces = 1000;

    /// <summary>The longest line read: the longest line this journal writes is about 20 000 bytes once escaped.</summary>
    internal const int LongestLine = 64 * 1024;

    private const byte NewLine = (byte)'\n';
    private const string At = "{\"at\":\"";

    private static readonly UTF8Encoding Lenient = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

    private readonly string directory;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="time">The clock the calls are stamped with.</param>
    /// <param name="skipped">Told why a line was skipped or a call not kept; a warning on the standard error by default.</param>
    public FileAiUsageJournal(string directory, TimeProvider? time = null, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? (message => Console.Error.WriteLine("WARNING " + message));
    }

    public bool Record(TeamSpaceId teamSpaceId, AiCalled call)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(call);
        var file = FileOf(teamSpaceId, FileName);
        try
        {
            var line = JsonSerializer.SerializeToUtf8Bytes(AiCallLine.Of(time.GetUtcNow(), call), AiCallLineJson.Default.AiCallLine);
            var gate = StoreFiles.InProcess(file);
            gate.Wait();
            try
            {
                Append(teamSpaceId, file, line);
            }
            finally
            {
                gate.Release();
            }

            return true;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            skipped($"Cannot append to the AI usage journal {file}: {failed.GetType().Name}");
            return false;
        }
    }

    public bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(reader);
        try
        {
            var gate = StoreFiles.InProcess(FileOf(teamSpaceId, FileName));
            gate.Wait();
            try
            {
                foreach (var file in new[] { FileOf(teamSpaceId, PreviousName), FileOf(teamSpaceId, FileName) })
                {
                    if (Exists(file) && File.GetLastWriteTimeUtc(file) >= since.UtcDateTime)
                    {
                        Read(teamSpaceId, file, since, reader);
                    }
                }
            }
            finally
            {
                gate.Release();
            }

            return true;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            skipped($"Cannot read the AI usage journal of {teamSpaceId.Value}: {unreadable.GetType().Name}");
            return false;
        }
    }

    public IReadOnlyList<TeamSpaceId> TeamSpaces()
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        return [.. Directory.EnumerateDirectories(directory)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => TeamSpaceId.IsTeamSpace(name) && File.Exists(Path.Combine(directory, name, FileName)))
            .Order(StringComparer.Ordinal)
            .Take(Spaces)
            .Select(name => new TeamSpaceId(name))];
    }

    /// <summary>Whether the line, as this journal writes it, starts with a time before this one: such a line is not parsed. Any other line is.</summary>
    internal static bool KeptBefore(string line, DateTimeOffset since)
    {
        if (!line.StartsWith(At, StringComparison.Ordinal))
        {
            return false;
        }

        var end = line.IndexOf('"', At.Length);
        if (end < 0)
        {
            return false;
        }

        try
        {
            return StoreFiles.Instant(line[At.Length..end]) < since;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private string FileOf(TeamSpaceId teamSpaceId, string name) => Path.Combine(directory, teamSpaceId.Value, name);

    private static bool Exists(string file) => File.Exists(file) || Directory.Exists(file);

    private void Append(TeamSpaceId teamSpaceId, string file, byte[] line)
    {
        StoreFiles.RefuseLinks(file);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using var stream = StoreFiles.Open(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        if (stream.Length > LargestFile)
        {
            SetAside(stream, FileOf(teamSpaceId, PreviousName));
        }

        if (!EndsALine(stream))
        {
            stream.WriteByte(NewLine);
        }

        stream.Write(line);
        stream.WriteByte(NewLine);
        stream.Flush(flushToDisk: true);
    }

    /// <summary>The full file becomes the previous one, replaced at once so that a reader never sees it half written; the file starts again.</summary>
    private static void SetAside(FileStream stream, string previous)
    {
        StoreFiles.RefuseLinks(previous);
        var copy = Path.Combine(Path.GetDirectoryName(previous)!, "ai-calls." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var written = new FileStream(copy, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Seek(0, SeekOrigin.Begin);
                stream.CopyTo(written);
                written.Flush(flushToDisk: true);
            }

            File.Move(copy, previous, overwrite: true);
        }
        finally
        {
            File.Delete(copy);
        }

        stream.SetLength(0);
    }

    /// <summary>Whether the file is empty or ends a line; leaves the stream at its end.</summary>
    private static bool EndsALine(FileStream stream)
    {
        if (stream.Length == 0)
        {
            return true;
        }

        stream.Seek(-1, SeekOrigin.End);
        var ends = stream.ReadByte() == NewLine;
        stream.Seek(0, SeekOrigin.End);
        return ends;
    }

    private void Read(TeamSpaceId teamSpaceId, string file, DateTimeOffset since, Action<AiCallEntry> reader)
    {
        using var stream = StoreFiles.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        foreach (var line in Lines(stream, file))
        {
            if (!string.IsNullOrWhiteSpace(line) && !KeptBefore(line, since) && Entry(teamSpaceId, file, line) is { } entry && entry.At >= since)
            {
                reader(entry);
            }
        }
    }

    /// <summary>The lines of the stream one at a time, none held beyond its bound: a line longer than <see cref="LongestLine"/> bytes is skipped, as one no call of this journal is.</summary>
    private IEnumerable<string> Lines(Stream stream, string file)
    {
        var line = new MemoryStream();
        var buffer = new byte[8192];
        var tooLong = false;
        int count;
        while ((count = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            for (var index = 0; index < count; index++)
            {
                if (buffer[index] == NewLine)
                {
                    if (tooLong)
                    {
                        skipped($"Skipped a line of the AI usage journal {file} beyond {LongestLine} bytes");
                    }
                    else
                    {
                        yield return Lenient.GetString(line.GetBuffer(), 0, (int)line.Length);
                    }

                    (line.Position, tooLong) = (0, false);
                    line.SetLength(0);
                }
                else if (line.Length < LongestLine)
                {
                    line.WriteByte(buffer[index]);
                }
                else
                {
                    tooLong = true;
                }
            }
        }

        if (tooLong)
        {
            skipped($"Skipped a line of the AI usage journal {file} beyond {LongestLine} bytes");
        }
        else if (line.Length > 0)
        {
            yield return Lenient.GetString(line.GetBuffer(), 0, (int)line.Length);
        }
    }

    private AiCallEntry? Entry(TeamSpaceId teamSpaceId, string file, string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, AiCallLineJson.Default.AiCallLine)?.Entry(teamSpaceId);
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException)
        {
            skipped($"Skipped an unreadable line of the AI usage journal {file}");
            return null;
        }
    }
}

/// <summary>One AI call as a line of the journal file. Additions only.</summary>
internal sealed record AiCallLine(string At, string Provider, string? Model = null, string? Skill = null, string? Input = null, int Accepted = 0, int Asked = 0, string? Reason = null)
{
    internal static AiCallLine Of(DateTimeOffset at, AiCalled call) => new(
        StoreFiles.InstantText(at),
        call.Provider.Identifier,
        Cut(call.Model, FileAiUsageJournal.LongestName),
        Cut(call.Skill, FileAiUsageJournal.LongestSkill),
        Cut(call.Input, FileAiUsageJournal.LongestInput),
        call.Score.Accepted,
        call.Score.Asked,
        call.Reason.Text());

    internal AiCallEntry Entry(TeamSpaceId teamSpaceId) => new(
        teamSpaceId,
        StoreFiles.Instant(At),
        new AiCalled(
            new AiProvider(Provider),
            Cut(Model, FileAiUsageJournal.LongestName),
            Cut(Skill, FileAiUsageJournal.LongestSkill),
            Cut(Input, FileAiUsageJournal.LongestInput),
            new AiScore(Accepted, Asked),
            AiCallReasonExtensions.WithText(Reason)));

    /// <summary>The text cut to its bound, a character the cut would tear and a lone surrogate written as U+FFFD.</summary>
    private static string Cut(string? text, int longest)
    {
        var given = text ?? string.Empty;
        var kept = new StringBuilder(Math.Min(given.Length, longest));
        for (var index = 0; index < given.Length && index < longest; index++)
        {
            var character = given[index];
            if (char.IsHighSurrogate(character) && index + 1 < given.Length && char.IsLowSurrogate(given[index + 1]))
            {
                if (index + 1 >= longest)
                {
                    break;
                }

                kept.Append(character).Append(given[++index]);
            }
            else
            {
                kept.Append(char.IsSurrogate(character) ? '�' : character);
            }
        }

        return kept.ToString();
    }
}

/// <summary>The JSON of a journal line, generated at build time (Native AOT, no reflection): camel-case names, nulls left out.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(AiCallLine))]
internal sealed partial class AiCallLineJson : JsonSerializerContext;
