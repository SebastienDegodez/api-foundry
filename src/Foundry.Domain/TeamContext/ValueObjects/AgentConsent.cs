using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a person consented their agent to read of the team contexts (FR-203, FR-205, NFR-02): the one team space they
/// connected it for, bounded at each reading by the team spaces they belong to now. The administration of the platform is
/// no team space and opens no context. A team asked that is not the readable one, another team as much as a team that does
/// not exist, opens none: both answer alike.
/// </summary>
public sealed class AgentConsent
{
    private readonly TeamSpaceId? consented;
    private readonly ValueList<TeamSpaceId> memberOf;

    public AgentConsent(TeamSpaceId? consented, IEnumerable<TeamSpaceId> memberOf)
    {
        this.consented = consented;
        this.memberOf = memberOf.ToValueList();
    }

    /// <summary>The team contexts the agent may read: the consented team space while the person belongs to it, else none.</summary>
    public ValueList<TeamSpaceId> Readable() => memberOf.Where(team => team == consented).Take(1).ToValueList();

    /// <summary>The team space whose context an asked name opens: the readable one, asked by its name or by none; else none.</summary>
    public TeamSpaceId? Opens(string? asked) =>
        Readable().FirstOrDefault(team => string.IsNullOrWhiteSpace(asked) || team.Value == asked);
}
