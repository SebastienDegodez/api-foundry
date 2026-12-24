using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the decisions about the partner companies, openings and masks, in the folder the replicas share (FR-601, FR-602, Q1):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/partner-decisions.jsonl</c>, one line per decision
/// (<see cref="PartnerDecisionLines"/>), appended under the exclusive lock of the file after reading it under the same lock,
/// so that a decision is never kept twice under one identifier and an answer to a proposal is admitted on all that was decided before it; never rewritten, never through a link.
/// </summary>
internal sealed class FilePartnerDecisionJournal(string directory, Action<string>? skipped = null) : IPartnerDecisionJournalGateway
{
    private readonly string file = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, "partner-decisions.jsonl");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken) =>
        PartnerDecisionLines.DecisionsOf(await KeptAsync(cancellationToken), skipped);

    public async Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken) =>
        PartnerDecisionLines.MasksOf(await KeptAsync(cancellationToken), skipped);

    public Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        return AppendAsync(id, PartnerDecisionLines.LineOf(id, decision), null, cancellationToken);
    }

    public Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, Func<PartnerDecisions, bool> admitted, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        return AppendAsync(id, PartnerDecisionLines.LineOf(id, decision), admitted, cancellationToken);
    }

    public Task RecordAsync(PartnerDecisionId id, PartnerMaskDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        return AppendAsync(id, PartnerDecisionLines.LineOf(id, decision), null, cancellationToken);
    }

    /// <summary>The lines of the journal; none before the first decision.</summary>
    private async Task<List<string>> KeptAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            return [];
        }

        StoreFiles.RefuseLinks(file);
        await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
        return await LinesAsync(stream, cancellationToken);
    }

    private async Task AppendAsync(PartnerDecisionId id, string decision, Func<PartnerDecisions, bool>? admitted, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
            var lines = await LinesAsync(stream, cancellationToken);
            if (lines.Any(line => PartnerDecisionLines.IdOf(line, skipped) == id.Text) || admitted?.Invoke(PartnerDecisionLines.DecisionsOf(lines, skipped)) == false)
            {
                return;
            }

            // A line a crash tore has no line break: this decision starts a line of its own, never the end of that one.
            var line = Encoding.UTF8.GetBytes((await StoreFiles.EndsWithALineAsync(stream, cancellationToken) ? string.Empty : "\n") + decision + "\n");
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
