using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the roles of the team spaces in the folder the replicas share (A2.2):
/// <c>&lt;foundry.decisions.directory&gt;/.access/roles.jsonl</c>, one line per decision (<see cref="RoleLines"/>), never kept
/// twice under one identifier (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileRoleJournal(string directory) : IRoleJournalGateway, IKeptRolesGateway
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "roles.jsonl"));

    public async Task<SpaceRoles> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(space);
        return RoleLines.RolesOf(await file.ReadAsync(cancellationToken), space);
    }

    public async Task<InstanceRoles> ReadAllAsync(CancellationToken cancellationToken) =>
        RoleLines.AllRolesOf(await file.ReadAsync(cancellationToken));

    /// <summary>Every line, in the order they were appended.</summary>
    internal Task<IReadOnlyList<string>> LinesAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    /// <summary>Appends, under this identifier, the decision <paramref name="next"/> takes from every line, none being appended meanwhile.</summary>
    internal Task AppendAsync(RoleDecisionId id, Func<IReadOnlyList<string>, JoinAcceptance> next, CancellationToken cancellationToken) => file.AppendAsync(lines =>
    {
        var (space, decision) = next(lines);
        return RoleLines.LineOf(space, id, decision);
    }, cancellationToken);

    public Task RecordAsync(TeamSpaceId space, RoleDecisionId id, RoleDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(space);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        return file.AppendUnlessAsync(lines => lines.Any(line => RoleLines.IdOf(line) == id.Text), RoleLines.LineOf(space, id, decision), cancellationToken);
    }
}
