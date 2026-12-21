using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The name of a partner company as the platform declares it (« Lumen Bank »); its slug for a company no longer declared.</summary>
internal static class PartnerCompanyNames
{
    public static string Of(IPartnerCompanySettings companies, PartnerCompanyId company) =>
        companies.Companies().FirstOrDefault(declared => declared.Id == company)?.Name ?? company.Value;
}
