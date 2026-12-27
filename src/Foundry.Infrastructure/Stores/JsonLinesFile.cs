using System.Text;
using System.Text.Json;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// A journal of JSON lines in the folder the replicas share: read under a shared lock, appended under the exclusive lock of
/// the file after reading it under the same lock, so that two replicas never append what the journal already keeps; never
/// rewritten, never through a link. An append a crash cut short was never acknowledged: its torn end is not read, and the next
/// append takes its place, unless the journal is one whose lost end must be noticed (<see cref="RefusingATornEnd"/>).
/// </summary>
internal sealed class JsonLinesFile
{
    private readonly string file;
    private readonly bool refusesATornEnd;

    internal JsonLinesFile(string file)
        : this(file, false)
    {
    }

    private JsonLinesFile(string file, bool refusesATornEnd)
    {
        this.file = file;
        this.refusesATornEnd = refusesATornEnd;
    }

    /// <summary>
    /// The same journal, but a torn end is neither read nor replaced: both fail with <see cref="InvalidDataException"/>, since nothing tells an
    /// append cut short from a decision cut afterwards.
    /// </summary>
    internal static JsonLinesFile RefusingATornEnd(string file) => new(file, true);

    /// <summary>The lines that are not blank, in their order; none before the first one.</summary>
    internal async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            return [];
        }

        StoreFiles.RefuseLinks(file);
        await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
        return LinesOf(await WholeLinesAsync(stream, cancellationToken));
    }

    /// <summary>Appends <paramref name="line"/> unless <paramref name="kept"/> says the lines read under the lock already keep it.</summary>
    internal Task AppendUnlessAsync(Func<IReadOnlyList<string>, bool> kept, string line, CancellationToken cancellationToken) =>
        AppendAsync(lines => kept(lines) ? null : line, cancellationToken);

    /// <summary>Appends the line <paramref name="next"/> gives from those read under the lock; nothing when it gives none.</summary>
    internal Task AppendAsync(Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken) =>
        AppendAsync((lines, _) => Task.FromResult(next(lines)), cancellationToken);

    /// <summary>The same, <paramref name="next"/> reading what else it needs while the lock is held: never this very file.</summary>
    internal async Task AppendAsync(Func<IReadOnlyList<string>, CancellationToken, Task<string?>> next, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
            var whole = await WholeLinesAsync(stream, cancellationToken);
            if (await next(LinesOf(whole), cancellationToken) is not { } line)
            {
                return;
            }

            stream.SetLength(whole.Length);
            stream.Seek(0, SeekOrigin.End);
            await stream.WriteAsync(Encoding.UTF8.GetBytes((EndsALine(whole) ? "" : "\n") + line + "\n"), cancellationToken);
            await stream.FlushAsync(cancellationToken);
            stream.Flush(flushToDisk: true);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>What the file holds from its start, without the end of an append cut short: text after the last end of line that is no JSON.</summary>
    private async Task<ReadOnlyMemory<byte>> WholeLinesAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var read = new MemoryStream();
        await stream.CopyToAsync(read, cancellationToken);
        ReadOnlyMemory<byte> all = read.ToArray();
        var ended = all.Span.LastIndexOf((byte)'\n') + 1;
        if (IsJson(all[ended..]))
        {
            return all;
        }

        return refusesATornEnd && ended < all.Length ? throw new InvalidDataException("the last line is cut short") : all[..ended];
    }

    private static List<string> LinesOf(ReadOnlyMemory<byte> whole) =>
        [.. Encoding.UTF8.GetString(whole.Span).Split('\n').Where(line => !string.IsNullOrWhiteSpace(line))];

    private static bool EndsALine(ReadOnlyMemory<byte> whole) => whole.IsEmpty || whole.Span[^1] == (byte)'\n';

    private static bool IsJson(ReadOnlyMemory<byte> text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
