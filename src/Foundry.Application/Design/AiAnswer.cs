using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// What an AI engine answered: the model version that answered and, per gap in the order of the question, its reply
/// (the JSON value it proposes and the skill it says it applied, E4.1, each if any). Untrusted.
/// </summary>
public sealed record AiAnswer(string Model, ValueList<AiReply> Replies)
{
    /// <summary>
    /// Each reply as an answer whose origin names the skill it cites when that skill is one of those sent (E4.1); a reply
    /// without a value is no answer.
    /// </summary>
    public static List<GapAnswer?> Of(AiAnswer? answer, AiProvider provider, AiSkills skills) =>
        answer is null
            ? []
            : [.. answer.Replies.Select(reply => reply.Value is { } json ? GapAnswer.Of(json, provider, answer.Model, skills.CitationOf(reply.Skill)) : null)];

    /// <summary>
    /// The answers the generation may use: none without the engine's answer, and none without the call's trace in the
    /// journal (no AI value without its trace).
    /// </summary>
    public static IReadOnlyList<AnsweredGap>? Used(AiAnswer? answer, bool journaled, IReadOnlyList<AnsweredGap> given) =>
        journaled && answer is not null ? given : null;
}