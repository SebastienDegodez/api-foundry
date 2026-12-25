using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The decisions about the partner companies in the folder the replicas share (FR-603):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/partner-companies.jsonl</c>, one line per declaration, change or withdrawal
/// (<see cref="PartnerCompanyLines"/>), appended under the exclusive lock of the file after the decisions it holds admitted
/// it under the same lock, so that two administrators never both declare one company or one issuer, nor one overwrite what the
/// other decided; never rewritten, never through a link. The last line, when a crash tore it, was never acknowledged: it is skipped,
/// and the next decision takes its place. No file is no company until this replica has read or written it once; gone after that, its volume is gone
/// with it, and reading it fails rather than telling that no company is declared, as it does when the file cannot be opened.
/// </summary>
internal sealed class FilePartnerCompanyJournal(string directory, Action<string>? skipped = null) : IPartnerCompanyJournalGateway
{
    private readonly string file = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, "partner-companies.jsonl");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;
    private volatile bool held;

    public async Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken)
    {
        // Before the file is opened: a decision recorded meanwhile creates it, and its absence, already seen, is no lost volume.
        var expected = held;
        try
        {
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
            held = true;
            return PartnerCompanyLines.CompaniesOf(await LinesAsync(stream, cancellationToken), skipped);
        }
        catch (Exception absent) when (!expected && absent is (FileNotFoundException or DirectoryNotFoundException))
        {
            // Neither the file nor, on a new instance, its folder: no company was ever declared.
            return PartnerCompanies.None;
        }
    }

    public async Task RecordAsync(PartnerCompanyDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(decision);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await using var stream = await StoreFiles.OpenAsync(file, held ? FileMode.Open : FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
            held = true;
            var lines = await LinesAsync(stream, cancellationToken);
            if (!PartnerCompanyLines.Admits(lines, decision, skipped))
            {
                return;
            }

            await CutTornLineAsync(stream, cancellationToken);
            // A last line whole but without its line break: this decision starts a line of its own, never the end of that one.
            var line = Encoding.UTF8.GetBytes((await StoreFiles.EndsWithALineAsync(stream, cancellationToken) ? string.Empty : "\n") + PartnerCompanyLines.LineOf(decision) + "\n");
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

    /// <summary>The lines that are not blank, read from the start, but the last one when a crash tore it.</summary>
    private async Task<IEnumerable<string>> LinesAsync(Stream stream, CancellationToken cancellationToken)
    {
        var lines = (await TextAsync(stream, cancellationToken)).Split('\n');
        if (!IsTorn(lines[^1]))
        {
            return lines.Where(line => !string.IsNullOrWhiteSpace(line));
        }

        skipped("the last line of the journal of the partner companies was torn by a crash: its decision was never made");
        return lines[..^1].Where(line => !string.IsNullOrWhiteSpace(line));
    }

    /// <summary>Takes off the last line when a crash tore it: left there, it would be read as a whole one once another follows it.</summary>
    private static async Task CutTornLineAsync(Stream stream, CancellationToken cancellationToken)
    {
        var bytes = new byte[stream.Length];
        stream.Seek(0, SeekOrigin.Begin);
        await stream.ReadExactlyAsync(bytes, cancellationToken);
        var last = bytes.AsSpan().LastIndexOf((byte)'\n') + 1;
        if (IsTorn(Encoding.UTF8.GetString(bytes.AsSpan(last))))
        {
            stream.SetLength(last);
        }
    }

    private static async Task<string> TextAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false, false), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        return await reader.ReadToEndAsync(cancellationToken);
    }

    /// <summary>Whether what follows the last line break is the beginning of a line, never ended.</summary>
    private static bool IsTorn(string last) => !string.IsNullOrWhiteSpace(last) && !PartnerCompanyLines.IsWhole(last);
}
