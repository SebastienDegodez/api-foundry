using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the declarations of the sandbox repository in the folder the replicas share (FR-604):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/sandbox-repository.jsonl</c>, one line per declaration
/// (<see cref="SandboxRepositoryLines"/>), the last one in force (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileSandboxRepositoryJournal(string directory) : ISandboxRepositoryJournalGateway
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, "sandbox-repository.jsonl"));

    public async Task<SandboxRepository?> CurrentAsync(CancellationToken cancellationToken) => SandboxRepositoryLines.CurrentOf(await file.ReadAsync(cancellationToken));

    public Task RecordAsync(SandboxDeclarationId id, SandboxRepository repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(repository);
        return file.AppendUnlessAsync(lines => SandboxRepositoryLines.Hold(lines, id), SandboxRepositoryLines.LineOf(id, repository), cancellationToken);
    }
}
