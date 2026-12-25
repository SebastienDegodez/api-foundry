using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the requests in the folder the replicas share (A2.10): <c>&lt;foundry.decisions.directory&gt;/.access/join-requests.jsonl</c>, whose
/// exclusive lock (<see cref="JsonLinesFile"/>) is held while anything is decided on a request, the role an acceptance gives included; that one is
/// decided under the lock of the journal of the roles too, always taken second, so that no role given directly comes in between.
/// A file of its own: a replica of an earlier version reads the journal of the roles, where such a line would stop it.
/// </summary>
internal sealed class FileJoinRequestLines(string directory, FileRoleJournal roles) : IJoinRequestLines
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "join-requests.jsonl"));

    public async Task<KeptJoinLines> ReadAsync(CancellationToken cancellationToken) =>
        new(await file.ReadAsync(cancellationToken).ConfigureAwait(false), await roles.LinesAsync(cancellationToken).ConfigureAwait(false));

    public Task AppendAsync(Func<KeptJoinLines, string> next, CancellationToken cancellationToken) =>
        file.AppendAsync(async (lines, token) => next(new KeptJoinLines(lines, await roles.LinesAsync(token).ConfigureAwait(false))), cancellationToken);

    public Task GiveAsync(RoleDecisionId id, Func<KeptJoinLines, JoinAcceptance> next, CancellationToken cancellationToken) => file.AppendAsync(async (lines, token) =>
    {
        await roles.AppendAsync(id, given => next(new KeptJoinLines(lines, given)), token).ConfigureAwait(false);
        return null;
    }, cancellationToken);
}
