namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: another decision was made about the partner company since it was read (FR-603): what was typed on it would overwrite that decision.</summary>
public sealed class PartnerCompanyChangedException(string company) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerCompanyChanged";

    /// <summary>The name of the company now.</summary>
    public string Company { get; } = company;
}
