using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// One AI call, as the journal keeps it (§11 Audit): the provider asked, the model version that answered, the skill it
/// was asked to apply, what it was sent (the gaps' operation, path and name, never a value), its score, and why it was
/// made (E1.7).
/// </summary>
public sealed record AiCalled(AiProvider Provider, string Model, string Skill, string Input, AiScore Score, AiCallReason Reason)
{
    /// <summary>
    /// The call as the journal keeps it: the model that answered, or the one asked when none did, the skills sent and the
    /// gaps asked (where they are, never a value).
    /// </summary>
    public static AiCalled Of(EnabledEngine engine, AiAnswer? answer, AiSkills skills, IReadOnlyList<AskedField> fields, AiScore score, AiCallReason reason) =>
        new(engine.Provider, answer?.Model ?? engine.Model, AiCallSkills.Of(skills.Skills), AiCallInput.Of(fields), score, reason);

    /// <summary>A call about gaps no written output answers yet.</summary>
    public AiCalled(AiProvider provider, string model, string skill, string input, AiScore score)
        : this(provider, model, skill, input, score, AiCallReason.UnwrittenGaps)
    {
    }
}
