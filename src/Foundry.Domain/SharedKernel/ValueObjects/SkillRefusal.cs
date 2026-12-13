namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A skill or an agent refused (E4.1, AC « skill invalide écarté »): its <see cref="SkillPlace"/>, naming the faulty
/// file, and the <see cref="SkillDefect"/> that refuses it. A refusal never stops a generation: it goes on without it.
/// </summary>
public sealed record SkillRefusal(SkillPlace Place, SkillDefect Defect);
