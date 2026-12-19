using System.Text.Json.Serialization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Read model of <c>get_team_context</c> (FR-203, FR-205, NFR-02): the team contexts the agent may read, and the context
/// asked, none when it is not one of them: another team's context and a team that does not exist answer alike, without it.
/// </summary>
public sealed record TeamContextViewModel(
    ValueList<string> Readable,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TeamContextViewModel.Context? Asked)
{
    /// <summary>
    /// The context of one team space, as its <c>.foundry/</c> folder holds it: its dictionaries, its memory files, its
    /// rules (left out without <c>.foundry/rules/audit.yaml</c>) and its skills and agents.
    /// </summary>
    public sealed record Context(
        string Team,
        ValueList<Values> Dictionaries,
        ValueList<Values> Memory,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Rules? Rules,
        ValueList<Skill> Skills);

    /// <summary>
    /// A dictionary or a memory file: its file name, the field it targets, its values, and whether that field names a
    /// credential (test passwords are flagged, never refused: their values are masked, NFR-04).
    /// </summary>
    public sealed record Values(string Name, string Field, ValueList<string> Items, bool Credentials);

    /// <summary>The rules of <c>.foundry/rules/audit.yaml</c>: the version, the sets turned on and the level of each rule.</summary>
    public sealed record Rules(int Version, ValueList<string> Sets, ValueList<RuleLevel> Levels);

    /// <summary>A rule and its level, as the team wrote them.</summary>
    public sealed record RuleLevel(string Rule, string Level);

    /// <summary>A skill or an agent: its name, its kind, where it comes from, its description and its instructions.</summary>
    public sealed record Skill(string Name, string Kind, string From, string Description, string Instructions);
}
