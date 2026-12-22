namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the platform already knows this partner company, declared or seeded by its settings (FR-603, Q4).</summary>
public sealed class PartnerCompanyAlreadyDeclaredException(string company) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerCompanyAlreadyDeclared";

    /// <summary>The name of the company, as the platform knows it.</summary>
    public string Company { get; } = company;
}
