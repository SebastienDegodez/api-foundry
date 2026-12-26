namespace Foundry.Application.Access.Published;

/// <summary>Refusal: the journal of the trusted pipelines cannot be read (EP-007): Foundry then trusts none, that of an SDK repository included, and nobody authorises nor revokes one.</summary>
public sealed class TrustedPipelinesUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrustedPipelinesUnreadable";
}
