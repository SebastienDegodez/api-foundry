using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the team spaces in the folder the replicas share (A2.2):
/// <c>&lt;foundry.decisions.directory&gt;/.access/spaces.jsonl</c>, one line per decision (<see cref="SpaceLines"/>), admitted again
/// under the exclusive lock of the file (<see cref="JsonLinesFile"/>). A file of its own: a replica of an earlier version reads the
/// journal of the roles, where such a line would stop it.
/// </summary>
internal sealed class FileSpaceJournal(string directory) : ISpaceJournalGateway
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "spaces.jsonl"));

    public async Task<SpaceRegister> ReadAsync(CancellationToken cancellationToken) => SpaceLines.RegisterOf(await file.ReadAsync(cancellationToken));

    public Task RecordAsync(RoleDecisionId id, SpaceDecision decision, CancellationToken cancellationToken) =>
        file.AppendUnlessAsync(lines => !SpaceLines.Admit(lines, id, decision), SpaceLines.LineOf(id, decision), cancellationToken);
}
