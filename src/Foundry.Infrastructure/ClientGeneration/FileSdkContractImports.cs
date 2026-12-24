using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The contracts Foundry imported for the SDK repositories in the folder the replicas share (EP-007):
/// <c>&lt;foundry.decisions.directory&gt;/.client-generation/sdk-contracts.jsonl</c>, one line per import
/// (<see cref="SdkContractLines"/>), never kept twice under one identifier (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileSdkContractImports(string directory, TimeProvider clock, Action<string>? skipped = null) : ISdkContractImportJournalGateway
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".client-generation", "sdk-contracts.jsonl"));
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<SdkContractImports> ReadAsync(CancellationToken cancellationToken) => SdkContractLines.ImportsOf(await file.ReadAsync(cancellationToken), skipped);

    public Task RecordAsync(SdkContractImportId id, SdkContractImported imported, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(imported);
        return file.AppendUnlessAsync(lines => lines.Any(line => SdkContractLines.IdOf(line, skipped) == id.Text), SdkContractLines.LineOf(id, imported, clock.GetUtcNow()), cancellationToken);
    }
}
