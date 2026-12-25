using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ReadSdkContractQuery"/> (EP-007 AC-01, AC-03), for those <see cref="SdkContractReaders"/> admits: the last
/// version of the contract Foundry imported for the SDK, or the version of the commit asked; refused with
/// <see cref="SdkContractNotImportedException"/> when it imported none, or not that one. With it, the changes of that version whose
/// guide is published: what the reader may already compare in the contract, and that a guide exists.
/// </summary>
public sealed class ReadSdkContractUseCase(
    ISdkRepositoryIdentitiesGateway identities,
    IUserAuthorization authorization,
    ISdkApiOwners owners,
    ISdkContractImportsGateway imports,
    ISdkContractsInForce contracts)
{
    public async Task<SdkContractViewModel> HandleAsync(ReadSdkContractQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var imported = await imports.ReadAsync(cancellationToken);
        await RequireReaderAsync(query, imported, cancellationToken);
        var revision = (query.Reference is { } reference ? imported.At(query.Target, reference) : imported.LastOf(query.Target))
            ?? throw new SdkContractNotImportedException(query.Target.Api);
        var api = new ApiIdentity(query.Target.Api, revision.Version);
        return new SdkContractViewModel(api.Name.Value, api.Version.Value, revision.Origin.Source.Repository.Value, revision.Origin.Commit.Value, contracts.MockOf(api))
        {
            Guides = await contracts.GuidedChangesOfAsync(api, cancellationToken),
        };
    }

    /// <summary>The CI of the run, else the signed-in person.</summary>
    private Task RequireReaderAsync(ReadSdkContractQuery query, SdkContractImports imported, CancellationToken cancellationToken) => query.Run is { } run
        ? SdkContractReaders.RequireAsync(run, query.Target, identities, imported, cancellationToken)
        : SdkContractReaders.RequireAsync(authorization, query.Target, owners, cancellationToken);
}
