using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the agents in the folder the replicas share (A6.5): <c>&lt;foundry.decisions.directory&gt;/.access/agents.jsonl</c>, appended under
/// the exclusive lock of the file (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileAgentLines(string directory) : IAgentLines
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "agents.jsonl"));

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    public Task AppendAsync(Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken) => file.AppendAsync(next, cancellationToken);
}
