using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of a journal in the folder the replicas share: <c>&lt;foundry.decisions.directory&gt;/.access/&lt;name&gt;.jsonl</c>, appended under the
/// exclusive lock of the file (<see cref="JsonLinesFile"/>).
/// </summary>
internal abstract class FileJournalLines(string directory, string name) : IJournalLines
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", name + ".jsonl"));

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    public Task AppendAsync(string id, Func<IReadOnlyList<string>, string> next, CancellationToken cancellationToken) => file.AppendAsync(next, cancellationToken);
}
