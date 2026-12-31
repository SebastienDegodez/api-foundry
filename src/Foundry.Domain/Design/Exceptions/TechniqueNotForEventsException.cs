namespace Foundry.Domain.Design;

/// <summary>Refusal of a technique that does not suit the messages of an API of events.</summary>
public sealed class TechniqueNotForEventsException(string technique) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TechniqueNotForEvents";

    public string Technique { get; } = technique;
}
