using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the reviews of the migration guides in the folder the replicas share (FR-304):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/migration-guides.jsonl</c>, one line per review
/// (<see cref="MigrationGuideLines"/>), appended under the exclusive lock of the file after reading it under the same lock,
/// so that two replicas never keep two reviews of one guide; never rewritten, never through a link.
/// </summary>
internal sealed class FileMigrationGuideJournal(string directory, Action<string>? skipped = null) : IMigrationGuideJournalGateway
{
    private readonly string file = Path.Combine(Path.GetFullPath(directory), ".catalogue", "migration-guides.jsonl");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<MigrationGuideReviews> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        if (!File.Exists(file))
        {
            return MigrationGuideReviews.None;
        }

        StoreFiles.RefuseLinks(file);
        await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
        return MigrationGuideLines.ReviewsOf(await LinesAsync(stream, cancellationToken), api, skipped);
    }

    public async Task RecordAsync(ApiName api, MigrationGuideReview review, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(review);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
            if (MigrationGuideLines.ReviewsOf(await LinesAsync(stream, cancellationToken), api, skipped).Of(review.Guide) is not null)
            {
                return;
            }

            var line = Encoding.UTF8.GetBytes(MigrationGuideLines.LineOf(api, review) + "\n");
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
