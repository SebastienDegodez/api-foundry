using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// An append-only journal of each team space: one JSON object per line in
/// <c>&lt;directory&gt;/&lt;team space&gt;/&lt;file&gt;</c>, appended, never rewritten. Several replicas may share the
/// directory: an append holds an exclusive lock of the file and a read a shared one. A file that does not end a line (a
/// crash tore the last append) gets one before the next append, so that the next line stays readable. A read streams the
/// lines, a byte that is not UTF-8 (a character torn by a crash) replaced, and gives every line that is not blank; the
/// journal that reads them skips those it cannot read. A team space reads only its own file (§11 Isolation). An access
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
    internal void Append(TeamSpaceId teamSpaceId, byte[] line)
    {
        var file = FileOf(teamSpaceId);
        StoreFiles.RefuseLinks(file);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        lock (StoreFiles.InProcess(file))
        {
            using var stream = StoreFiles.Open(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, patience);
            if (!EndsALine(stream))
            {
                stream.WriteByte(NewLine);
            }

            stream.Seek(0, SeekOrigin.End);
            stream.Write(line);
            stream.WriteByte(NewLine);
            stream.Flush(flushToDisk: true);
        }
    }

    /// <summary>The lines of this team space's journal that are not blank, in the order they were appended; none without a file.</summary>
    internal IReadOnlyList<string> Lines(TeamSpaceId teamSpaceId)
    {
        var file = FileOf(teamSpaceId);
        lock (StoreFiles.InProcess(file))
        {
            if (!File.Exists(file) && !Directory.Exists(file))
            {
                return [];
            }

            try
            {
                using var stream = StoreFiles.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read, patience);
                using var reader = new StreamReader(stream, Lenient, detectEncodingFromByteOrderMarks: false);
                var lines = new List<string>();
                while (reader.ReadLine() is { } line)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        lines.Add(line);
                    }
                }

                return lines;
            }
            catch (FileNotFoundException)
            {
                return [];
            }
        }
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
}
