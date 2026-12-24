using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the partner companies of the platform (FR-601, FR-603), those its settings seed and those an administrator declared,
/// read anew at each call, so that a company just declared, changed or withdrawn is known as it is to every replica without a restart.
/// </summary>
public interface IPartnerCompaniesGateway
{
    /// <summary>The companies, by name; none when the platform knows none.</summary>
    Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken);
}
