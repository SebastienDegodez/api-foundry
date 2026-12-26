namespace Foundry.Application.Access;

/// <summary>Refusal: the issuer gave no answer Foundry can rely on (EP-007): whether the organisation exists is not known.</summary>
public sealed class ForgeIssuerUnreachableException(Exception? cause = null) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ForgeIssuerUnreachable";
}
