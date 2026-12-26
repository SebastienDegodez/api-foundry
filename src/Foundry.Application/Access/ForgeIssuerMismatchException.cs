namespace Foundry.Application.Access;

/// <summary>Refusal: what answers at the address of the issuer is not the issuer of this organisation: it names another one, publishes no key or sends elsewhere (EP-007).</summary>
public sealed class ForgeIssuerMismatchException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ForgeIssuerMismatch";
}
