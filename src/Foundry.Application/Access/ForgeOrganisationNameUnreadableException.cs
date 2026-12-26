namespace Foundry.Application.Access;

/// <summary>Refusal: the name typed for an organisation cannot be read (EP-007).</summary>
public sealed class ForgeOrganisationNameUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ForgeOrganisationNameUnreadable";
}
