using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// What an AI engine is asked: the provider to ask, the gaps of one generation in their order, and the skills of the
/// company and of the team it applies (E4.1). No value is ever part of it.
/// </summary>
public sealed record AiQuestion(AiProvider Provider, ValueList<AskedField> Fields, ValueList<AskedSkill> Skills)
{
    /// <summary>The question of a team space without skill.</summary>
    public AiQuestion(AiProvider provider, ValueList<AskedField> fields)
        : this(provider, fields, [])
    {
    }
}
