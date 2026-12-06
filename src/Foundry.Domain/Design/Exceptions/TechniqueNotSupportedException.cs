namespace Foundry.Domain.Design;

/// <summary>Refusal of a technique code Foundry does not know.</summary>
public sealed class TechniqueNotSupportedException(string technique) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TechniqueNotSupported";

    public string Technique { get; } = technique;
}
