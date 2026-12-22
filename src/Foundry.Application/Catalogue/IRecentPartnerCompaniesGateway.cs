using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the queries anyone may ask at the address of a portal (FR-603, NFR-07): the partner companies as they were read a
/// moment ago, so that many requests never become as many readings of what the platform keeps. A company this replica has just
/// declared is among them.
/// </summary>
public interface IRecentPartnerCompaniesGateway
{
    /// <summary>
    /// The companies, by name, read a second ago at most; <see cref="PartnerCompaniesUnavailableException"/> when they cannot be
    /// read, or when too many requests wait for them.
    /// </summary>
    Task<PartnerCompanies> ReadRecentAsync(CancellationToken cancellationToken);
}
