using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Read model of the Context screen's zone 5 (E4.1): each skill or agent the team space applies through its AI, without
/// its instructions, and each file refused with its reason (Java <c>TeamSkillList</c>).
/// </summary>
public sealed record TeamSkillListViewModel(ValueList<TeamSkillListViewModel.ListedSkill> Skills, ValueList<TeamSkillListViewModel.RefusedSkill> Refused)
{
    /// <summary>
    /// A skill or an agent: its name, where it comes from (<c>company</c> or <c>team</c>), its kind (<c>skill</c> or
    /// <c>agent</c>), its file, its description and the commit it was read at, if any.
    /// </summary>
    public sealed record ListedSkill(string Name, string From, string Kind, string File, string Description, string? Commit);

    /// <summary>A refused file: where it comes from, its path and the code of its reason.</summary>
    public sealed record RefusedSkill(string From, string File, string Reason);
}
