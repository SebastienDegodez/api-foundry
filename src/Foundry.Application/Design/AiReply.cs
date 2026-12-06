namespace Foundry.Application.Design;

/// <summary>
/// The AI's reply about one gap: the JSON value it proposes, if any, and the name of the skill it says it applied, if
/// any (E4.1). The value and its skill travel together, so that a skill is never read as the one of another gap.
/// Untrusted.
/// </summary>
public sealed record AiReply(string? Value, string? Skill);
