using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the dates of the calendar in the folder the replicas share (FR-305, Q4):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/service-ends.jsonl</c>, one line per announcement
/// (<see cref="ServiceEndLines"/>), appended under the exclusive lock of the file after reading it under the same lock, so
/// that an announcement is never kept twice under one identifier; never rewritten, never through a link.
/// </summary>
internal sealed class FileServiceEndJournal(string directory, Action<string>? skipped = null) : IServiceEndJournalGateway, IKeptServiceEndsGateway
{
    private readonly string file = Path.Combine(Path.GetFullPath(directory), ".catalogue", "service-ends.jsonl");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<ServiceEndAnnouncements> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        if (!File.Exists(file))
        {
            return ServiceEndAnnouncements.None;
        }

        StoreFiles.RefuseLinks(file);
        await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
        return ServiceEndLines.AnnouncementsOf(await LinesAsync(stream, cancellationToken), api, skipped);
    }

    public async Task RecordAsync(ApiName api, AnnouncementId id, ServiceEndAnnouncement announcement, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(announcement);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
            if ((await LinesAsync(stream, cancellationToken)).Any(line => ServiceEndLines.IdOf(line, skipped) == id.Text))
            {
                return;
            }

            var line = Encoding.UTF8.GetBytes(ServiceEndLines.LineOf(api, id, announcement) + "\n");
            stream.Seek(0, SeekOrigin.End);
            await stream.WriteAsync(line, cancellationToken);
            await stream.FlushAsync(cancellationToken);
            stream.Flush(flushToDisk: true);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The lines that are not blank, read from the start; a line torn by a crash is skipped as unreadable.</summary>
    private static async Task<List<string>> LinesAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false, false), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        return [.. text.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line))];
    }
}
