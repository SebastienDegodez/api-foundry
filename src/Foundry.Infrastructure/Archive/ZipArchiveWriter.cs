using System.IO.Compression;
using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Archive;

/// <summary>
/// Packs the proposed files into a ZIP archive with <see cref="ZipArchive"/>, entries in the given order, UTF-8 names, a
/// fixed timestamp so the same files give the same archive. A path that could leave the folder an archive is extracted
/// into (<c>..</c>, an absolute path, a drive, a backslash) is refused with <see cref="ArgumentException"/>: nothing
/// that could write elsewhere is ever packed (zip slip, §11 Isolation).
/// </summary>
internal sealed class ZipArchiveWriter : IArchiveWriterGateway
{
    private static readonly DateTimeOffset EntryTime = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static byte[] Packed(ProposedFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var entries = files.ToList();
        entries.ForEach(file => RequireInsideTheArchive(file.Path));
        using var archive = new MemoryStream();
        using (var zip = new ZipArchive(archive, ZipArchiveMode.Create, leaveOpen: true, new UTF8Encoding(false)))
        {
            entries.ForEach(file => Add(zip, file));
        }

        return archive.ToArray();
    }

    public ValueTask<byte[]> PackAsync(ProposedFiles files, CancellationToken cancellationToken) => ValueTask.FromResult(Packed(files));

    private static void Add(ZipArchive zip, ProposedFile file)
    {
        var entry = zip.CreateEntry(file.Path, CompressionLevel.Optimal);
        entry.LastWriteTime = EntryTime;
        using var content = entry.Open();
        content.Write(new UTF8Encoding(false).GetBytes(file.Content));
    }

    private static void RequireInsideTheArchive(string path)
    {
        var segments = path.Split('/');
        var leaves = path.Length == 0
            || path.StartsWith('/')
            || path.Contains('\\', StringComparison.Ordinal)
            || path.Contains('\0', StringComparison.Ordinal)
            || path.Contains(':', StringComparison.Ordinal)
            || segments.Any(segment => segment is ".." or "." or "");
        if (leaves)
        {
            throw new ArgumentException("A file path must stay inside the archive: " + path, nameof(path));
        }
    }
}
