using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>What became of a call of an agent as the entry point and the storage write it (A6.11): <c>done</c>, <c>refused</c>, <c>failed</c>.</summary>
public static class AgentOutcomes
{
    /// <summary>The outcome this text names; none when it names none.</summary>
    public static AgentOutcome? Read(string? text) => Enum.GetValues<AgentOutcome>().Cast<AgentOutcome?>().FirstOrDefault(outcome => TextOf(outcome!.Value) == text);

    public static string TextOf(AgentOutcome outcome) => outcome.ToString().ToLowerInvariant();
}
