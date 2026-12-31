using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="CheckApiSeenQuery"/> (A5.2, NFR-A02): an API the catalogue the last pass kept does not hold, or private to a team of
/// which the caller is not, answers <see cref="ApiNotInCatalogueException"/>, the same one, so that a call that names it learns neither from an
/// empty answer nor from a refusal of their rights. Every API is unknown before the first pass.
/// </summary>
public sealed class CheckApiSeenUseCase(IKeptCatalogueGateway catalogue, IUserAuthorization authorization)
{
    public async Task HandleAsync(CheckApiSeenQuery query, CancellationToken cancellationToken)
    {
        if ((await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken))?.Entries.Named(query.Api) is null)
        {
            throw new ApiNotInCatalogueException(query.Api);
        }
    }
}
