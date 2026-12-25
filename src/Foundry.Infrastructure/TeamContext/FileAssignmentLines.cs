using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The lines of the journal in the folder the replicas share (A4.1): <c>&lt;foundry.decisions.directory&gt;/.access/api-assignments.jsonl</c>,
/// appended under the exclusive lock of the file (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileAssignmentLines(string directory) : IAssignmentLines
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "api-assignments.jsonl"));

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    public Task AppendAsync(string id, Func<IReadOnlyList<string>, CancellationToken, Task<string?>> next, CancellationToken cancellationToken) =>
        file.AppendAsync(next, cancellationToken);
}
