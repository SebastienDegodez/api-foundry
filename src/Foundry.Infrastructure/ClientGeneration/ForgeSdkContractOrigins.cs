using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="ISdkContractOriginsGateway"/> (EP-007): the file the importer of the API reads in a repository an
/// administrator bound, told by Test design's published <see cref="IDesignOwnedApis"/>, and the commit whose text declares the
/// name and the version Microcks holds, the most recent one, read on the forge of that repository (<see cref="ISdkContractForge"/>)
/// and identified by Contract governance (<see cref="IContractIdentities"/>). A contract that already changed again since is
/// thus never taken for the version in force. What Microcks imports is read once by an instance, which looks for the commits of
/// one pass. Microcks not answering is <see cref="SdkContractUnreadableException"/>.
/// </summary>
internal sealed class ForgeSdkContractOrigins(IReadOnlyDictionary<Forge, ISdkContractForge> forges, IDesignOwnedApis owned, IContractIdentities identities)
    : ISdkContractOriginsGateway
{
    private Task<IReadOnlyList<PublishedOwnedApi>>? imported;

    public async Task<ContractOrigin?> OriginOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        foreach (var file in await FilesOfAsync(api, cancellationToken).ConfigureAwait(false))
        {
            var source = new ContractSource(file.Repository, new RepositoryPath(file.Path));
            if (await OriginInAsync(source, file.Revision, api, cancellationToken).ConfigureAwait(false) is { } origin)
            {
                return origin;
            }
        }

        return null;
    }

    public async Task<SdkContractFile?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(origin);
        return forges.GetValueOrDefault(origin.Source.Repository.Forge) is { } forge && await forge.FileAtAsync(origin, cancellationToken).ConfigureAwait(false) is { } bytes
            ? new SdkContractFile(bytes)
            : null;
    }

    private async Task<IReadOnlyList<PublishedContractFile>> FilesOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            imported ??= owned.ImportedAsync(cancellationToken).AsTask();
            return (await imported.ConfigureAwait(false)).FirstOrDefault(one => one.Api == api)?.ContractFiles ?? [];
        }
        catch (MicrocksUnavailableException)
        {
            throw new SdkContractUnreadableException(api.Name);
        }
    }

    private async Task<ContractOrigin?> OriginInAsync(ContractSource source, string? revision, ApiIdentity api, CancellationToken cancellationToken)
    {
        if (forges.GetValueOrDefault(source.Repository.Forge) is not { } forge)
        {
            return null;
        }

        foreach (var commit in await forge.CommitsOfAsync(source, revision, cancellationToken).ConfigureAwait(false))
        {
            var origin = new ContractOrigin(source, commit);
            if (await forge.FileAtAsync(origin, cancellationToken).ConfigureAwait(false) is { } bytes
                && identities.Identify(Encoding.UTF8.GetString(bytes)) is { OfEvents: false, OfGraphQl: false, OfGrpc: false } declared
                && ApiIdentity.Of(declared.Name, declared.Version) == api)
            {
                return origin;
            }
        }

        return null;
    }
}
