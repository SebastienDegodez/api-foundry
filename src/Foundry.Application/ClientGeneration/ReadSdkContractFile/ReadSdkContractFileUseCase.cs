using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ReadSdkContractFileQuery"/> (EP-007 AC-01), for those <see cref="SdkContractReaders"/> admits: the bytes git
/// holds, read by Foundry with its own rights. Only a repository and a commit it imported for that SDK are read, at the path it
/// knows; anything else, or what git no longer holds, is refused with <see cref="SdkContractNotImportedException"/>, without
/// asking the forge.
/// </summary>
public sealed class ReadSdkContractFileUseCase(
    ISdkRepositoryIdentitiesGateway identities,
    IUserAuthorization authorization,
    ISdkApiOwners owners,
    ISdkContractImportsGateway imports,
    ISdkContractOriginsGateway origins)
{
    public async Task<SdkContractFile> HandleAsync(ReadSdkContractFileQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var imported = await imports.ReadAsync(cancellationToken);
        await RequireReaderAsync(query, imported, cancellationToken);
        var revision = imported.At(query.Target, query.Reference) ?? throw new SdkContractNotImportedException(query.Target.Api);
        return await origins.FileAtAsync(revision.Origin, cancellationToken) ?? throw new SdkContractNotImportedException(query.Target.Api);
    }

    /// <summary>The CI of the run, else the signed-in person.</summary>
    private Task RequireReaderAsync(ReadSdkContractFileQuery query, SdkContractImports imported, CancellationToken cancellationToken) => query.Run is { } run
        ? SdkContractReaders.RequireAsync(run, query.Target, identities, imported, cancellationToken)
        : SdkContractReaders.RequireAsync(authorization, query.Target, owners, cancellationToken);
}
