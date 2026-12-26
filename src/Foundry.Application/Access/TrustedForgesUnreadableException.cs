namespace Foundry.Application.Access;

/// <summary>Refusal: the journal of the trusted forges cannot be read (EP-007): Foundry then trusts no organisation, and nobody declares nor withdraws one.</summary>
public sealed class TrustedForgesUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrustedForgesUnreadable";
}
