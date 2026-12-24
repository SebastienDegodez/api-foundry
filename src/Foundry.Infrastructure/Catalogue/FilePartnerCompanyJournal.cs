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
/// other decided; never rewritten, never through a link. No file is no company until this replica has read or written it once; gone after that, its volume is gone
/// with it, and reading it fails rather than telling that no company is declared, as it does when the file cannot be opened.
/// </summary>
internal sealed class FilePartnerCompanyJournal(string directory, Action<string>? skipped = null) : IPartnerCompanyJournalGateway
{
    private readonly string file = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, "partner-companies.jsonl");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;
    private volatile bool held;

    public async Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
            held = true;
            return PartnerCompanyLines.CompaniesOf(await LinesAsync(stream, cancellationToken), skipped);
        }
        catch (Exception absent) when (!held && absent is (FileNotFoundException or DirectoryNotFoundException))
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
            if (!PartnerCompanyLines.Admits(await LinesAsync(stream, cancellationToken), decision, skipped))
            {
                return;
            }

            // A line a crash tore has no line break: this decision starts a line of its own, never the end of that one.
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

    /// <summary>The lines that are not blank, read from the start; a line torn by a crash is skipped as unreadable.</summary>
    private static async Task<List<string>> LinesAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false, false), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        return [.. text.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line))];
    }
}
