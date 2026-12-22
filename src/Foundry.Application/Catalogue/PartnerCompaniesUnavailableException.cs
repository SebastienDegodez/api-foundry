namespace Foundry.Application.Catalogue;

/// <summary>
/// The partner companies cannot be read for now, or too many requests wait for them (FR-603): refused with
/// <c>PartnerCompaniesUnavailable</c> (503), asked again a second later. It says nothing of any company.
/// </summary>
public sealed class PartnerCompaniesUnavailableException(Exception? failure = null) : Exception(Reason, failure)
{
    public const string Reason = "PartnerCompaniesUnavailable";
}
