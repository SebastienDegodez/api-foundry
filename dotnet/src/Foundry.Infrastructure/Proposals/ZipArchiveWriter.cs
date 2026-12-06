using System.IO.Compression;
using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Packs the proposed files into a ZIP archive, one entry per file at its repository path, in UTF-8, every entry dated
/// 1980-01-01 so that the same files always give the same bytes.
/// </summary>
public sealed class ZipArchiveWriter : IArchiveWriterGateway
{
    private static readonly DateTimeOffset EntryTime = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public byte[] Pack(ProposedFiles files)
    {
        using var archive = new MemoryStream();
        using (var zip = new ZipArchive(archive, ZipArchiveMode.Create, leaveOpen: true, Encoding.UTF8))
        {
            foreach (var file in files)
            {
                var entry = zip.CreateEntry(file.Path, CompressionLevel.Optimal);
                entry.LastWriteTime = EntryTime;
                using var content = entry.Open();
                content.Write(Encoding.UTF8.GetBytes(file.Content));
            }
        }

        return archive.ToArray();
    }
}
