using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The AI's answer for one gap (E4.5): the JSON value it proposes, untrusted, and the origin the value takes once its
/// field's schema accepts it (<c>ai &lt;provider&gt; &lt;model&gt;</c>, with the skill it applied, E4.1).
/// </summary>
public sealed record GapAnswer(string Json, ValueOrigin Origin)
{
    /// <summary>
    /// The answer of an engine of this provider and model: its value takes the origin of the skill it cites when that
    /// skill is one of those sent (<paramref name="citation"/>, <c>&lt;name&gt;@&lt;commit&gt;</c>), the provider and
    /// model alone otherwise (E4.1).
    /// </summary>
    public static GapAnswer Of(string json, AiProvider provider, string model, string? citation) =>
        new(json, citation is null ? ValueOrigin.SuggestedBy(provider, model) : ValueOrigin.SuggestedBy(provider, model, citation));
}
