namespace Foundry.Domain.Access;

/// <summary>Refusal: no organisation of this identifier is declared, or no more (EP-007).</summary>
public sealed class ForgeOrganisationNotDeclaredException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ForgeOrganisationNotDeclared";
}
