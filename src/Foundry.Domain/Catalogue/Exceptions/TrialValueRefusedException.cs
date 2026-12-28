namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: a value changed for a trial has no place in the request of the example, or cannot be sent there (P1.5); nothing is sent. Names the value, never says it.</summary>
public sealed class TrialValueRefusedException(string name) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrialValueRefused";

    /// <summary>The name of the parameter, or <c>body</c>.</summary>
    public string Name { get; } = name;
}
