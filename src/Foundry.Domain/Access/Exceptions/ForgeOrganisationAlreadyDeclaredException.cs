namespace Foundry.Domain.Access;

/// <summary>Refusal: an organisation of this identifier is declared already, maybe under another name (EP-007).</summary>
public sealed class ForgeOrganisationAlreadyDeclaredException(ForgeOrganisationName declared) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ForgeOrganisationAlreadyDeclared";

    /// <summary>The name it is declared under.</summary>
    public ForgeOrganisationName Declared { get; } = declared;
}
