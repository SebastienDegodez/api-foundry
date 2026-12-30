using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the writing of the « public » view reads of an API (A5.2): the operations the last pass of the catalogue kept, and the names
/// nobody who did not sign in may read in their texts (FR-607), those of the partner companies among them.
/// </summary>
public interface IPublicContentSources : IKeptApiOperationsGateway, IInternalNameSources
{
    /// <summary>The partner companies of the platform (<see cref="IPartnerCompaniesGateway"/>).</summary>
    Task<PartnerCompanies> CompaniesAsync(CancellationToken cancellationToken);
}
