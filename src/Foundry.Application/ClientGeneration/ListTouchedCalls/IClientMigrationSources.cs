using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: what a migration reads of the Foundry instance, with the person's identity (FR-505): the comparisons of the versions
/// of an API, each change as the portal classified it (FR-301), and the contract of the version aimed at. An answer that is not
/// the portal's is refused with <see cref="MigrationSourceUnreadableException"/>, never read as « nothing changes ».
/// </summary>
public interface IClientMigrationSources
{
    Task<MigrationComparisons> ComparisonsOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The contract of this very version; refused with <see cref="MigrationNotServedException"/> when the catalogue does not serve it.</summary>
    Task<ServedClientContract> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
