namespace Foundry.Application.Shared;

/// <summary>Refusal of a personal token, in the same words whether nobody created it, it is badly written, or its person has no role left in its team space (A6.1): the answer tells none apart.</summary>
public sealed class PersonalTokenRefusedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PersonalTokenRefused";
}
