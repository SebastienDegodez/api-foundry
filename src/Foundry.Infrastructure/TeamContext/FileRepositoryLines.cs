using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The lines of the journal in the folder the replicas share (A2.8): <c>&lt;foundry.decisions.directory&gt;/.access/repositories.jsonl</c>,
/// appended under the exclusive lock of the file (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileRepositoryLines(string directory) : IRepositoryLines
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "repositories.jsonl"));

    public IAssignmentLines Assignments { get; } = new FileAssignmentLines(directory);

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    public Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken) => file.AppendAsync(next, cancellationToken);
}
