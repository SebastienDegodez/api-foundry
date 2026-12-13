namespace Foundry.Domain.SharedKernel;

/// <summary>Where a skill or an agent was read and at which version (E4.1): its <see cref="SkillPlace"/> and the <see cref="SkillVersion"/> of its folder.</summary>
public sealed record SkillSource(SkillPlace Place, SkillVersion Version);
