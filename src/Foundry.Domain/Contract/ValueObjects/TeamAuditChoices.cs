using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// What a team space wrote in its <c>.foundry/rules/audit.yaml</c> (E1.18): a version, the sets it names and the level of each
/// rule; or nothing, when it wrote no file. Decides the ruleset its contract audits use: the one it composed, named after the
/// team space and the version, « foundry v1 » when it wrote none.
/// </summary>
public sealed class TeamAuditChoices
{
    private readonly int version;
    private readonly (IReadOnlyList<string> Sets, IReadOnlyDictionary<string, string> Levels)? written;

    private TeamAuditChoices(int version, (IReadOnlyList<string> Sets, IReadOnlyDictionary<string, string> Levels)? written)
    {
        this.version = version;
        this.written = written;
    }

    /// <summary>The choices a team space wrote: its version, the sets it names, the level of each rule it sets.</summary>
    public static TeamAuditChoices Written(int version, IReadOnlyList<string> sets, IReadOnlyDictionary<string, string> levels) =>
        new(version, (sets, levels));

    /// <summary>A team space that wrote no choices.</summary>
    public static TeamAuditChoices None() => new(0, null);

    /// <summary>
    /// The ruleset this team space audits with (E1.18): the one it composed, or « foundry v1 » when it wrote none. The choices
    /// translate into <see cref="RuleChoices"/> when asked for the ruleset. Refuses a version below 1, which throws
    /// <see cref="ArgumentOutOfRangeException"/> (the imported audit does not map it to a reason, a known gap), and an entry
    /// Foundry does not know, which throws <see cref="AuditRulesInvalidException"/>; checked only when asked.
    /// </summary>
    public Ruleset RulesetOf(TeamSpaceId teamSpaceId) => written is { } w
        ? Ruleset.Of(new RuleIdentity(teamSpaceId.Value, version), RuleChoices.Of(w.Sets, w.Levels))
        : Ruleset.Foundry();

    /// <summary>
    /// The ruleset the contract of an API of this owner is audited with (FR-102): its one team's, « foundry v1 » for none or
    /// several. The choices of that team are read only when it is the owner's one team.
    /// </summary>
    public static Ruleset RulesetOfOwner(ApiOwner owner, Func<TeamSpaceId, TeamAuditChoices> choicesOf) =>
        owner.Teams is [var team] ? choicesOf(team).RulesetOf(team) : Ruleset.Foundry();
}
