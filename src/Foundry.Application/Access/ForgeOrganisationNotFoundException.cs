namespace Foundry.Application.Access;

/// <summary>Refusal: the issuer publishes nothing for this identifier (EP-007): no organisation has it, as far as Azure DevOps tells.</summary>
public sealed class ForgeOrganisationNotFoundException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ForgeOrganisationNotFound";
}
