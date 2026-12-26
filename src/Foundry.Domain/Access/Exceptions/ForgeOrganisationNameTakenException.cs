namespace Foundry.Domain.Access;

/// <summary>Refusal: another organisation, of another identifier, is declared under this name (EP-007): nobody could tell them apart.</summary>
public sealed class ForgeOrganisationNameTakenException(ForgeOrganisation holder) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ForgeOrganisationNameTaken";

    /// <summary>The organisation declared under it.</summary>
    public ForgeOrganisation Holder { get; } = holder;
}
