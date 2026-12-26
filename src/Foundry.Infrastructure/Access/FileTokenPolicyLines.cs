using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the journal in the folder the replicas share (A6.2): <c>&lt;foundry.decisions.directory&gt;/.access/personal-token-policy.jsonl</c>,
/// appended under the exclusive lock of the file (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileTokenPolicyLines(string directory) : ITokenPolicyLines
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "personal-token-policy.jsonl"));

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    public Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken) => file.AppendAsync(next, cancellationToken);
}
