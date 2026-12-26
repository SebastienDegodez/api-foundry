namespace Foundry.Application.Access;

/// <summary>Refusal: the identifier typed is not one of an organisation of Azure DevOps (EP-007).</summary>
public sealed class ForgeOrganisationIdUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ForgeOrganisationIdUnreadable";
}
