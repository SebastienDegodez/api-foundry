using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ReadApiSdkRepositoriesQuery"/> (EP-007 AC-01): the SDK repositories of the API, each with its state, «
/// to initialise » until its owner team initialises it; none before an administrator gives one. Read by whoever reads the
/// page of the API, as the catalogue is: an API private to a team of which the caller is not (A5.2) has none, as one that
/// does not exist, so that its repositories never tell it exists.
/// </summary>
public sealed class ReadApiSdkRepositoriesUseCase(ISdkRepositoriesGateway repositories, IKeptCatalogueGateway catalogue, IUserAuthorization authorization)
{
    public async Task<IReadOnlyList<SdkRepositoryViewModel>> HandleAsync(ReadApiSdkRepositoriesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await HiddenAsync(query.Api, cancellationToken)
            ? []
            : SdkRepositoryViews.Of((await repositories.ReadAsync(cancellationToken)).Of(query.Api));
    }

    /// <summary>Whether the API is private to teams of which the caller is none, by the rule of the domain.</summary>
    private async Task<bool> HiddenAsync(ApiName api, CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.Entries.Named(api) is { } entry
        && (await catalogue.PrivateApisAsync(cancellationToken)).Hides(entry, authorization.TeamSpaces());
}
