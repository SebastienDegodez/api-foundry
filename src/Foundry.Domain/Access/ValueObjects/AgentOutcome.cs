namespace Foundry.Domain.Access;

/// <summary>What became of a call of an agent (A6.11).</summary>
public enum AgentOutcome
{
    /// <summary>It was served.</summary>
    Done = 1,

    /// <summary>It was refused: the agent may not do it, or calls too often.</summary>
    Refused = 2,

    /// <summary>It gave nothing: what it asks is not there, or not for its person, or it could not be served.</summary>
    Failed = 3,
}
