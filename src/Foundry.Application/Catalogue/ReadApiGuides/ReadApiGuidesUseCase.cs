using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiGuidesQuery"/>: the guides the last pass kept, for whoever sees the API. An API the person does not see is refused as an
/// unknown one (<see cref="ApiNotInCatalogueException"/>), and one no team owns with <see cref="ApiWithoutOwnerException"/>.
/// </summary>
public sealed class ReadApiGuidesUseCase(IKeptCatalogueGateway catalogue, IKeptApiGuidesGateway guides, IUserAuthorization authorization)
{
    public async Task<ApiGuidesViewModel> HandleAsync(ReadApiGuidesQuery query, CancellationToken cancellationToken)
    {
        var owner = await TeamWordsReaders.OwnerForAsync(catalogue, authorization, query.Api, cancellationToken);
        var kept = await guides.OfAsync(query.Api, cancellationToken);
        return new ApiGuidesViewModel(
            owner,
            [.. kept.Guides.Select(GuideOutlineViewModel.Of)],
            owner.FirstTeamAmong(authorization.TeamSpaces()) is null ? null : GuidesLeftOutViewModel.Of(kept.LeftOut));
    }
}
