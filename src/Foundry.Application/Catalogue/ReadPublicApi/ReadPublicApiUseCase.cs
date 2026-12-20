namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPublicApiQuery"/> (A5.2, AC-04, NFR-A02): the API of that name in the « public » view, with the date
/// of its pass; an API that is not public answers <see cref="ApiNotInCatalogueException"/>, the very refusal of an API that
/// does not exist, so that an internal or private API is neither guessed nor listed without signing in.
/// </summary>
public sealed class ReadPublicApiUseCase(IKeptPublicCatalogueGateway store)
{
    public async Task<PublicApiContextViewModel> HandleAsync(ReadPublicApiQuery query, CancellationToken cancellationToken)
    {
        var view = await store.ReadAsync(cancellationToken) ?? PublicCatalogueView.Empty;
        return view.Named(query.Api) is { } api ? new PublicApiContextViewModel(api, view.VerifiedAt) : throw new ApiNotInCatalogueException(query.Api);
    }
}
