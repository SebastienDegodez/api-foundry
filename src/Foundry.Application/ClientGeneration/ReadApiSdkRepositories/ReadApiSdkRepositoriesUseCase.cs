namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ReadApiSdkRepositoriesQuery"/> (EP-007 AC-01): the SDK repositories of the API, each with its state, «
/// to initialise » until its owner team initialises it; none before an administrator gives one. Read by whoever reads the
/// page of the API, as the catalogue is.
/// </summary>
public sealed class ReadApiSdkRepositoriesUseCase(ISdkRepositoriesGateway repositories)
{
    public async Task<IReadOnlyList<SdkRepositoryViewModel>> HandleAsync(ReadApiSdkRepositoriesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return SdkRepositoryViews.Of((await repositories.ReadAsync(cancellationToken)).Of(query.Api));
    }
}
