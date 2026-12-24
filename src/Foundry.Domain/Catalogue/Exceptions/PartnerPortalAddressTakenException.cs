namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the address already is, or was, that of the portal of another partner company (FR-603).</summary>
public sealed class PartnerPortalAddressTakenException(string company) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerPortalAddressTaken";

    /// <summary>The name of the company that has it.</summary>
    public string Company { get; } = company;
}
