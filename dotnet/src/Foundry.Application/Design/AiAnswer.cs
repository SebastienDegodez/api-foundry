using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// What an AI engine answered: the model version that answered and, per gap in the order of the question, the JSON value
/// it proposes, if any, and the name of the skill it says it applied, if any (E4.1). Untrusted.
/// </summary>
public sealed record AiAnswer(string Model, ValueList<string?> Values, ValueList<string?> Skills)
{
    /// <summary>An answer naming no skill for any gap.</summary>
    public AiAnswer(string model, ValueList<string?> values)
        : this(model, values, [.. values.Select(_ => (string?)null)])
    {
    }

    /// <summary>The skill named for the gap at this index, if any.</summary>
    public string? SkillAt(int index) => index >= Skills.Count ? null : Skills[index];
}
