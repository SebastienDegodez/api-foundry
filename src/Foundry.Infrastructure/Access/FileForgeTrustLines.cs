using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the journal in the folder the replicas share (EP-007): <c>&lt;foundry.decisions.directory&gt;/.access/trusted-forges.jsonl</c>,
/// appended under the exclusive lock of the file (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileForgeTrustLines(string directory) : IForgeTrustLines
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "trusted-forges.jsonl"));

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    public Task AppendAsync(string id, Func<IReadOnlyList<string>, string> next, CancellationToken cancellationToken) => file.AppendAsync(next, cancellationToken);
}
