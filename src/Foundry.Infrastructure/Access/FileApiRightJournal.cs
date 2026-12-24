using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the rights on single APIs in the folder the replicas share (A2.2):
/// <c>&lt;foundry.decisions.directory&gt;/.access/api-rights.jsonl</c>, one line per decision (<see cref="ApiRightLines"/>), never
/// kept twice under one identifier (<see cref="JsonLinesFile"/>). Beside the journal of the roles, never in it: a replica of an
/// earlier version would read such a line as the withdrawal of a role.
/// </summary>
internal sealed class FileApiRightJournal(string directory) : IApiRightJournalGateway, IKeptApiRightsGateway
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "api-rights.jsonl"));

    public async Task<ApiRights> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken) =>
        ApiRightLines.RightsOf(await file.ReadAsync(cancellationToken), space);

    public async Task<IReadOnlyList<ApiRights>> ReadAllAsync(CancellationToken cancellationToken) =>
        ApiRightLines.AllRightsOf(await file.ReadAsync(cancellationToken));

    public Task RecordAsync(TeamSpaceId space, RoleDecisionId id, ApiRightDecision decision, CancellationToken cancellationToken) =>
        file.AppendUnlessAsync(lines => lines.Any(line => ApiRightLines.IdOf(line) == id.Text), ApiRightLines.LineOf(space, id, decision), cancellationToken);
}
