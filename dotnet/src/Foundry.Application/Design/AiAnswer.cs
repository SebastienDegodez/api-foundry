using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// What an AI engine answered: the model version that answered and, per gap in the order of the question, its reply
/// (the JSON value it proposes and the skill it says it applied, E4.1, each if any). Untrusted.
/// </summary>
public sealed record AiAnswer(string Model, ValueList<AiReply> Replies);
