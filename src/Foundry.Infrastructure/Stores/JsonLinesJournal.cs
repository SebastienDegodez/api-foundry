using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// An append-only journal of each team space: one JSON object per line in
/// <c>&lt;directory&gt;/&lt;team space&gt;/&lt;file&gt;</c>, appended, never rewritten. Several replicas may share the
/// directory: an append holds an exclusive lock of the file and a read a shared one. A file that does not end a line (a
/// crash tore the last append) gets one before the next append, so that the next line stays readable. A read streams the
/// lines, a byte that is not UTF-8 (a character torn by a crash) replaced, and gives every line that is not blank; the
/// journal that reads them skips those it cannot read; a reader may stop before the end, and an append may first ask what
/// the file holds, under the same lock. A team space reads only its own file, never through a link (§11 Isolation). An access
/// waits for another replica holding the file up to the patience (<see cref="StoreFiles.LockPatience"/> by default).
/// </summary>
internal sealed class JsonLinesJournal(string directory, string fileName, TimeSpan? patience = null)
{
    private const byte NewLine = (byte)'\n';
    private static readonly UTF8Encoding Lenient = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

    private readonly string directory = Path.GetFullPath(directory);
    private readonly TimeSpan patience = patience ?? StoreFiles.LockPatience;

    /// <summary>The file of this team space's journal.</summary>
    internal string FileOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, fileName);

    /// <summary>Appends one line (the JSON of one record, without its end of line) and forces it to the disk.</summary>
    internal void Append(TeamSpaceId teamSpaceId, byte[] line) => AppendWhen(teamSpaceId, line, _ => true);

    /// <summary>
    /// Appends one line when <paramref name="admits"/>, given the lines the journal holds, accepts it, and forces it to the
    /// disk: the lines are read and the line appended under one exclusive lock, so that two replicas never both append on
    /// what they read before the other's line. <paramref name="admits"/> reads the lines as they stream, only within the
    /// call. Whether the line was appended.
    /// </summary>
    internal bool Append(TeamSpaceId teamSpaceId, byte[] line, Func<IEnumerable<string>, bool> admits) =>
        AppendWhen(teamSpaceId, line, stream => admits(LinesOf(stream)));

    /// <summary>
    /// Appends one line when the journal then holds at most <paramref name="most"/> bytes, the end of line a torn last
    /// append needs counted, and forces it to the disk: the size is measured and the line appended under one exclusive
    /// lock, so that two replicas never both fill the last room. Whether the line was appended.
    /// </summary>
    internal bool Append(TeamSpaceId teamSpaceId, byte[] line, long most) =>
        AppendWhen(teamSpaceId, line, stream => stream.Length + (EndsALine(stream) ? 0 : 1) + line.Length + 1 <= most);

    /// <summary>
    /// The asynchronous form of <see cref="Append(TeamSpaceId, byte[])"/>: the line is appended and forced to the disk under
    /// the in-process gate of the file (<see cref="StoreFiles.InProcess"/>, the one the synchronous paths hold) and the
    /// exclusive lock of the file, both waited for asynchronously.
    /// </summary>
    internal async Task AppendAsync(TeamSpaceId teamSpaceId, byte[] line, CancellationToken token)
    {
        await AppendWhenAsync(teamSpaceId, line, (_, _, _) => Task.FromResult(true), token);
    }

    /// <summary>
    /// The asynchronous form of <see cref="Append(TeamSpaceId, byte[], Func{IEnumerable{string}, bool})"/>: the lines are read
    /// asynchronously from the start of the file, under the same locks as the append, and given to <paramref name="admits"/>
    /// before the line is appended. Whether the line was appended.
    /// </summary>
    internal Task<bool> AppendAsync(TeamSpaceId teamSpaceId, byte[] line, Func<IEnumerable<string>, bool> admits, CancellationToken token) =>
        AppendWhenAsync(teamSpaceId, line, async (stream, _, cancel) => admits(await LinesOfAsync(stream, cancel)), token);

    /// <summary>
    /// The asynchronous form of <see cref="Append(TeamSpaceId, byte[], long)"/>: the same bound, measured and the line appended
    /// under the same locks, both waited for asynchronously. Whether the line was appended.
    /// </summary>
    internal Task<bool> AppendAsync(TeamSpaceId teamSpaceId, byte[] line, long most, CancellationToken token) =>
        AppendWhenAsync(teamSpaceId, line, (stream, endsALine, _) => Task.FromResult(stream.Length + (endsALine ? 0 : 1) + line.Length + 1 <= most), token);

    /// <summary>
    /// Appends the line when <paramref name="admits"/> accepts it, given the stream and whether the file ends a line (or is
    /// empty), then forces it to the disk. Whether the line was appended.
    /// </summary>
    private async Task<bool> AppendWhenAsync(TeamSpaceId teamSpaceId, byte[] line, Func<FileStream, bool, CancellationToken, Task<bool>> admits, CancellationToken token)
    {
        var file = FileOf(teamSpaceId);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(token);
        try
        {
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, token, patience);
            var endsALine = await EndsALineAsync(stream, token);
            if (!await admits(stream, endsALine, token))
            {
                return false;
            }

            if (!endsALine)
            {
                await stream.WriteAsync(new[] { NewLine }, token);
            }

            await stream.WriteAsync(line, token);
            await stream.WriteAsync(new[] { NewLine }, token);
            await stream.FlushAsync(token);
            stream.Flush(flushToDisk: true);
            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// The asynchronous form of <see cref="Read{T}(TeamSpaceId, Func{IEnumerable{string}, T})"/>: under the in-process gate and
    /// the shared lock of the file, the lines that are not blank are read asynchronously, then given to <paramref name="read"/>.
    /// Unlike the synchronous read, which streams them, the asynchronous one reads them all before <paramref name="read"/> runs.
    /// </summary>
    internal Task<T> ReadAsync<T>(TeamSpaceId teamSpaceId, Func<IEnumerable<string>, T> read, CancellationToken token) =>
        ReadLinesAsync(teamSpaceId, (stream, cancel) => AllLinesFromAsync(stream, cancel), read, token);

    /// <summary>
    /// The asynchronous form of <see cref="ReadLast{T}"/>: the same whole lines of the last <paramref name="most"/> bytes, read
    /// asynchronously under the same lock.
    /// </summary>
    internal Task<T> ReadLastAsync<T>(TeamSpaceId teamSpaceId, long most, Func<IEnumerable<string>, T> read, CancellationToken token) =>
        ReadLinesAsync(teamSpaceId, (stream, cancel) => LastLinesOfAsync(stream, most, cancel), read, token);

    /// <summary>
    /// The asynchronous form of <see cref="ReadFirst{T}"/>: the same whole lines of the first <paramref name="most"/> bytes,
    /// read asynchronously under the same lock.
    /// </summary>
    internal Task<T> ReadFirstAsync<T>(TeamSpaceId teamSpaceId, long most, Func<IEnumerable<string>, T> read, CancellationToken token) =>
        ReadLinesAsync(teamSpaceId, (stream, cancel) => FirstLinesOfAsync(stream, most, cancel), read, token);

    /// <summary>The lines of the file that the producer gives, the blank ones left out, under the in-process gate and the shared lock.</summary>
    private async Task<T> ReadLinesAsync<T>(
        TeamSpaceId teamSpaceId,
        Func<FileStream, CancellationToken, Task<List<string>>> lines,
        Func<IEnumerable<string>, T> read,
        CancellationToken token)
    {
        var file = FileOf(teamSpaceId);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(token);
        try
        {
            if (!File.Exists(file) && !Directory.Exists(file))
            {
                return read([]);
            }

            FileStream stream;
            try
            {
                stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, token, patience);
            }
            catch (FileNotFoundException)
            {
                return read([]);
            }

            await using (stream)
            {
                return read((await lines(stream, token)).Where(line => !string.IsNullOrWhiteSpace(line)));
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private bool AppendWhen(TeamSpaceId teamSpaceId, byte[] line, Func<FileStream, bool> admits)
    {
        var file = FileOf(teamSpaceId);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            using var stream = StoreFiles.Open(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, patience);
            if (!admits(stream))
            {
                return false;
            }

            if (!EndsALine(stream))
            {
                stream.WriteByte(NewLine);
            }

            stream.Write(line);
            stream.WriteByte(NewLine);
            stream.Flush(flushToDisk: true);
            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The lines of this team space's journal that are not blank, in the order they were appended; none without a file.</summary>
    internal IReadOnlyList<string> Lines(TeamSpaceId teamSpaceId) => Read<IReadOnlyList<string>>(teamSpaceId, lines => [.. lines]);

    /// <summary>
    /// What <paramref name="read"/> takes from the lines of this team space's journal that are not blank, in the order they
    /// were appended, under a shared lock: it reads them as they stream, only within the call, and may stop before the end;
    /// no line without a file.
    /// </summary>
    internal T Read<T>(TeamSpaceId teamSpaceId, Func<IEnumerable<string>, T> read) => Read(teamSpaceId, LinesOf, read);

    /// <summary>
    /// What <paramref name="read"/> takes, as <see cref="Read{T}(TeamSpaceId, Func{IEnumerable{string}, T})"/> does, from the
    /// whole lines of the last <paramref name="most"/> bytes of the journal only, whatever its size: the line the cut tears
    /// is left out.
    /// </summary>
    internal T ReadLast<T>(TeamSpaceId teamSpaceId, long most, Func<IEnumerable<string>, T> read) =>
        Read(teamSpaceId, stream => LastLinesOf(stream, most), read);

    /// <summary>
    /// What <paramref name="read"/> takes, as <see cref="Read{T}(TeamSpaceId, Func{IEnumerable{string}, T})"/> does, from the
    /// whole lines of the first <paramref name="most"/> bytes of the journal only: a line that ends beyond them, and every
    /// line after it, is left out.
    /// </summary>
    internal T ReadFirst<T>(TeamSpaceId teamSpaceId, long most, Func<IEnumerable<string>, T> read) =>
        Read(teamSpaceId, stream => FirstLinesOf(stream, most), read);

    private T Read<T>(TeamSpaceId teamSpaceId, Func<FileStream, IEnumerable<string>> lines, Func<IEnumerable<string>, T> read)
    {
        var file = FileOf(teamSpaceId);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            if (!File.Exists(file) && !Directory.Exists(file))
            {
                return read([]);
            }

            FileStream stream;
            try
            {
                stream = StoreFiles.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read, patience);
            }
            catch (FileNotFoundException)
            {
                return read([]);
            }

            using (stream)
            {
                return read(lines(stream));
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The lines of the file that are not blank, from its start, a byte that is not UTF-8 replaced.</summary>
    private static IEnumerable<string> LinesOf(FileStream stream) => AllLinesFrom(stream, 0).Where(line => !string.IsNullOrWhiteSpace(line));

    /// <summary>The lines that are not blank of the last <paramref name="most"/> bytes, the line the cut tears left out.</summary>
    private static IEnumerable<string> LastLinesOf(FileStream stream, long most)
    {
        var start = Math.Max(0, stream.Length - most);
        var lines = AllLinesFrom(stream, start);
        return (start > 0 && !StartsALine(stream, start) ? lines.Skip(1) : lines).Where(line => !string.IsNullOrWhiteSpace(line));
    }

    /// <summary>
    /// The lines that are not blank of the first <paramref name="most"/> bytes, read whole, never more: when the file goes
    /// beyond them, the line they tear is left out.
    /// </summary>
    private static IEnumerable<string> FirstLinesOf(FileStream stream, long most)
    {
        var first = new byte[Math.Min(stream.Length, most)];
        stream.Seek(0, SeekOrigin.Begin);
        stream.ReadExactly(first);
        var whole = stream.Length > first.Length ? Array.LastIndexOf(first, NewLine) + 1 : first.Length;
        return AllLinesFrom(new MemoryStream(first, 0, whole, writable: false), 0).Where(line => !string.IsNullOrWhiteSpace(line));
    }

    /// <summary>The asynchronous form of <see cref="LastLinesOf"/>: the lines of the last <paramref name="most"/> bytes, the torn one left out.</summary>
    private static async Task<List<string>> LastLinesOfAsync(FileStream stream, long most, CancellationToken token)
    {
        var start = Math.Max(0, stream.Length - most);
        stream.Seek(start, SeekOrigin.Begin);
        var lines = await AllLinesFromAsync(stream, token);
        return start > 0 && !await StartsALineAsync(stream, start, token) ? lines.Skip(1).ToList() : lines;
    }

    /// <summary>The asynchronous form of <see cref="FirstLinesOf"/>: the lines of the first <paramref name="most"/> bytes, read whole.</summary>
    private static async Task<List<string>> FirstLinesOfAsync(FileStream stream, long most, CancellationToken token)
    {
        var first = new byte[Math.Min(stream.Length, most)];
        stream.Seek(0, SeekOrigin.Begin);
        await stream.ReadExactlyAsync(first, token);
        var whole = stream.Length > first.Length ? Array.LastIndexOf(first, NewLine) + 1 : first.Length;
        await using var memory = new MemoryStream(first, 0, whole, writable: false);
        return await AllLinesFromAsync(memory, token);
    }

    /// <summary>The asynchronous form of <see cref="StartsALine"/>.</summary>
    private static async Task<bool> StartsALineAsync(FileStream stream, long position, CancellationToken token)
    {
        stream.Seek(position - 1, SeekOrigin.Begin);
        var previous = new byte[1];
        await stream.ReadExactlyAsync(previous, token);
        return previous[0] == NewLine;
    }

    /// <summary>Whether the byte before this position ends a line.</summary>
    private static bool StartsALine(FileStream stream, long position)
    {
        stream.Seek(position - 1, SeekOrigin.Begin);
        return stream.ReadByte() == NewLine;
    }

    /// <summary>Every line of the stream from this position, blank ones included, a byte that is not UTF-8 replaced.</summary>
    private static IEnumerable<string> AllLinesFrom(Stream stream, long position)
    {
        stream.Seek(position, SeekOrigin.Begin);
        using var reader = new StreamReader(stream, Lenient, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        while (reader.ReadLine() is { } line)
        {
            yield return line;
        }
    }

    /// <summary>The asynchronous form of <see cref="LinesOf"/>: the non-blank lines from the start of the stream, read asynchronously.</summary>
    private static async Task<IEnumerable<string>> LinesOfAsync(FileStream stream, CancellationToken token)
    {
        stream.Seek(0, SeekOrigin.Begin);
        return (await AllLinesFromAsync(stream, token)).Where(line => !string.IsNullOrWhiteSpace(line));
    }

    /// <summary>Every line of the stream from its start, blank ones included, read asynchronously, a byte that is not UTF-8 replaced.</summary>
    private static async Task<List<string>> AllLinesFromAsync(Stream stream, CancellationToken token)
    {
        var lines = new List<string>();
        using var reader = new StreamReader(stream, Lenient, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        while (await reader.ReadLineAsync(token) is { } line)
        {
            lines.Add(line);
        }

        return lines;
    }

    /// <summary>Whether the file is empty or ends a line; leaves the stream at its end.</summary>
    private static bool EndsALine(FileStream stream)
    {
        if (stream.Length == 0)
        {
            return true;
        }

        stream.Seek(-1, SeekOrigin.End);
        return stream.ReadByte() == NewLine;
    }

    /// <summary>
    /// The asynchronous form of <see cref="EndsALine"/>: the last byte is read asynchronously, and the stream is left at its end.
    /// </summary>
    private static async Task<bool> EndsALineAsync(FileStream stream, CancellationToken token)
    {
        if (stream.Length == 0)
        {
            return true;
        }

        stream.Seek(-1, SeekOrigin.End);
        var last = new byte[1];
        await stream.ReadExactlyAsync(last, token);
        return last[0] == NewLine;
    }
}
