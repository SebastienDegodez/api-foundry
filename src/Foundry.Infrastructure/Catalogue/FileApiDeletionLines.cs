using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The lines of the journal in the folder the replicas share (A2.9): <c>&lt;foundry.decisions.directory&gt;/.catalogue/api-deletions.jsonl</c>,
/// appended under the exclusive lock of the file (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileApiDeletionLines(string directory) : IApiDeletionLines
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, "api-deletions.jsonl"));

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    public Task AppendAsync(string id, Func<IReadOnlyList<string>, CancellationToken, Task<string?>> next, CancellationToken cancellationToken) =>
        file.AppendAsync(next, cancellationToken);
}
