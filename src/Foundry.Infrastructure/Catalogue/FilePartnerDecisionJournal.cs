using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the openings of the APIs to partner companies in the folder the replicas share (FR-601, Q1):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/partner-decisions.jsonl</c>, one line per decision
/// (<see cref="PartnerDecisionLines"/>), appended under the exclusive lock of the file after reading it under the same lock,
/// so that a decision is never kept twice under one identifier; never rewritten, never through a link.
/// </summary>
internal sealed class FilePartnerDecisionJournal(string directory, Action<string>? skipped = null) : IPartnerDecisionJournalGateway
{
    private readonly string file = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, "partner-decisions.jsonl");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            return PartnerDecisions.None;
        }

        StoreFiles.RefuseLinks(file);
        await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
        return PartnerDecisionLines.DecisionsOf(await LinesAsync(stream, cancellationToken), skipped);
    }

    public async Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
            if ((await LinesAsync(stream, cancellationToken)).Any(line => PartnerDecisionLines.IdOf(line, skipped) == id.Text))
            {
                return;
            }

            var line = Encoding.UTF8.GetBytes(PartnerDecisionLines.LineOf(id, decision) + "\n");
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
