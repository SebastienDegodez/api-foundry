using Foundry.Application.Shared;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ReadApiSdkRepositoriesQuery"/> (EP-007 AC-01): the SDK repositories of the API, each with its state, «
/// to initialise » until its owner team initialises it; none before an administrator gives one. Read by whoever reads the
/// page of the API, as the catalogue is: an API private to teams of which the caller is none (A5.2) has none, as one that
/// does not exist, so that its repositories never tell it exists. An identity of a partner company is refused
/// (<see cref="IUserAuthorization.RequireInternalUser"/>, FR-603).
/// </summary>
public sealed class ReadApiSdkRepositoriesUseCase(ISdkRepositoriesGateway repositories, ISdkApiSightingsGateway apis, IUserAuthorization authorization)
{
    public async Task<IReadOnlyList<SdkRepositoryViewModel>> HandleAsync(ReadApiSdkRepositoriesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        authorization.RequireInternalUser();
        return await apis.SeesAsync(query.Api, authorization.TeamSpaces(), cancellationToken)
            ? SdkRepositoryViews.Of((await repositories.ReadAsync(cancellationToken)).Of(query.Api))
            : [];
    }
}
