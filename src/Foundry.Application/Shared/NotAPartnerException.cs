namespace Foundry.Application.Shared;

/// <summary>
/// Refusal of a request only a person of a partner company may make, reading the « Portail partenaires » of their company
/// (FR-601, FR-603): an internal identity, or one issued for a partner company that does not name it in its groups.
/// </summary>
public sealed class NotAPartnerException() : Exception(Reason)
{
    public const string Reason = "NotAPartner";
}
